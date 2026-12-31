using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using UnityEngine;

namespace FLow
{
    // The authenticated adapter must deduplicate by (ownerUid, runId), including after a timeout.
    public interface IMonthlyPassBackend : IMonthlySettlementBackend
    {
        string Country { get; }
        string CountryBucket { get; }
        void SubmitPasses(PendingLevelPass[] passes, Action<MonthlyPassReply> complete);
    }

    [Serializable]
    public sealed class PendingLevelPass
    {
        public string runId, levelId, seasonId, appVersion, platform, country, countryBucket, installationId, ownerUid;
        public string difficulty;
        public int completedLevel, lifetimeLevelsCompleted, playCount, attemptCount;
        internal static string WireDifficulty(int value) => value switch
        {
            0=>"normal",1=>"hard",2=>"extreme",_=>null
        };
        internal int DifficultyIndex => difficulty switch
        {
            "normal"=>0,"hard"=>1,"extreme"=>2,_=>-1
        };
        public long completedAtUnixMilliseconds, nextAttemptAtUnixMilliseconds;
        internal PendingLevelPass Copy() => (PendingLevelPass)MemberwiseClone();
    }

    public sealed class MonthlyPassReply
    {
        public string ownerUid, seasonId;
        // Include previously accepted duplicates in accepted. Only explicit permanent failures belong in rejected.
        public string[] accepted, rejected;
        // Authoritative totals after processing this batch. A negative value indicates no snapshot.
        public int score=-1, wins=-1;
    }

    internal sealed class MonthlyPassQueue
    {
        [Serializable] sealed class State
        {
            public string owner, season;
            public long opening,end;
            public int score, wins;
            public List<PendingLevelPass> pending=new List<PendingLevelPass>();
            public List<string> recent=new List<string>();
        }

        readonly string key;
        readonly State state;
        readonly System.Random random=new System.Random();
        readonly ConcurrentQueue<(int token,MonthlyPassReply reply)> replies=new();
        PendingLevelPass[] flight;
        IMonthlyPassBackend transport;
        int generation;
        long timeout;
        internal int Count=>state.pending.Count;
        internal string Season=>state.season;
        internal long Opening=>state.opening;
        internal long End=>state.end;
        internal int Score=>state.score;
        internal int Wins=>state.wins;
        internal string Owner=>state.owner;
        internal bool Unreadable { get; }

        internal MonthlyPassQueue(string owner,string storageKey)
        {
            key=storageKey;
            foreach(string candidate in new[]{key,key+".mirror"})
            {
                if(!PlayerPrefs.HasKey(candidate))continue;
                try
                {
                    var saved=JsonUtility.FromJson<State>(PlayerPrefs.GetString(candidate));
                    if(saved==null || saved.owner!=owner || saved.pending==null || saved.recent==null ||
                       saved.score<0 || saved.wins<0)continue;
                    var ids=new HashSet<string>();
                    if(saved.pending.Exists(p=>!Valid(p,owner) || !ids.Add(p.runId)))continue;
                    state=saved;
                    return;
                }
                catch(ArgumentException) { }
            }
            Unreadable=PlayerPrefs.HasKey(key) || PlayerPrefs.HasKey(key+".mirror");
            state=new State{owner=owner};
            if(Unreadable)Debug.LogWarning("Monthly pass journal unreadable. Both copies retained.");
        }

        static bool Valid(PendingLevelPass p,string owner) => p!=null && p.ownerUid==owner &&
            !string.IsNullOrWhiteSpace(p.runId) && !string.IsNullOrWhiteSpace(p.seasonId) &&
            p.completedLevel>=FlowGame.FirstMonthlyScoredLevel && p.playCount>=1 &&
            p.DifficultyIndex>=0 && p.attemptCount>=0;

        void Save()
        {
            string data=JsonUtility.ToJson(state);
            PlayerPrefs.SetString(key,data);
            PlayerPrefs.SetString(key+".mirror",data);
            PlayerPrefs.Save();
        }

        internal void StoreBounds(long opening,long end)
        {
            if(Unreadable || (opening==Opening && end==End) ||
                !MonthlySeasonTime.HasValidBounds(Season,opening,end))return;
            state.opening=opening;
            state.end=end;
            Save();
        }

        internal void OpenSeason(string season)
        {
            if(Unreadable || !MonthlySeasonTime.IsLaterMonth(season,Season))return;
            state.opening=state.end=0;
            state.season=season;
            state.score=state.wins=0;
            Save(); // Previous requests keep their original season.
        }

        internal bool Enqueue(PendingLevelPass p,bool reachable)
        {
            if(!reachable || Unreadable || !Valid(p,Owner) || p.seasonId!=Season ||
               state.recent.Contains(p.runId) || state.pending.Exists(x=>x.runId==p.runId))return false;
            state.pending.Add(p.Copy());
            state.score=(int)Math.Min(int.MaxValue,(long)Score+FlowGame.MonthlyLeaderboardScore(p.DifficultyIndex,p.playCount));
            if(state.wins<int.MaxValue)state.wins++;
            Save();
            return true;
        }

        internal void CancelFlight()
        {
            generation++;
            flight=null;
            transport=null;
        }

        // Invoked on the Unity thread. Adapter callbacks may arrive late or from worker threads.
        internal void Flush(IMonthlyPassBackend service,long now,bool reachable)
        {
            if(Unreadable)return;
            if(service==null || service.OwnerUid!=Owner){CancelFlight();return;}
            if(flight!=null && !ReferenceEquals(service,transport))CancelFlight();
            while(replies.TryDequeue(out var item))
                if(flight!=null && item.token==generation)Finish(item.reply,now);
            if(flight!=null && now>=timeout)Finish(null,now);
            if(flight!=null || !reachable || !service.IsOnline || Count==0)return;
            var batch=new List<PendingLevelPass>(20);
            foreach(var p in state.pending)
            {
                if(p.nextAttemptAtUnixMilliseconds>now || batch.Count==20 ||
                   (batch.Count>0 && p.seasonId!=batch[0].seasonId))break;
                batch.Add(p);
            }
            if(batch.Count==0)return;
            int token=++generation;
            flight=batch.ToArray();
            transport=service;
            timeout=now+30000;
            try { service.SubmitPasses(Array.ConvertAll(flight,p=>p.Copy()),r=>replies.Enqueue((token,r))); }
            catch(Exception) { Finish(null,now); }
        }

        void Finish(MonthlyPassReply reply,long now)
        {
            var batch=flight;
            CancelFlight();
            string season=batch[0].seasonId;
            bool valid=reply!=null && reply.ownerUid==Owner && reply.seasonId==season;
            var accepted=new HashSet<string>(valid && reply.accepted!=null?reply.accepted:Array.Empty<string>());
            var rejected=new HashSet<string>(valid && reply.rejected!=null?reply.rejected:Array.Empty<string>());
            bool complete=true;
            foreach(var p in batch)
            {
                bool ok=accepted.Contains(p.runId), fail=rejected.Contains(p.runId);
                if(ok==fail)
                {
                    complete=false;
                    if(p.attemptCount<int.MaxValue)p.attemptCount++;
                    int seconds=Math.Min(300,2<<Math.Min(7,p.attemptCount))+random.Next(3);
                    p.nextAttemptAtUnixMilliseconds=now+seconds*1000L;
                    continue;
                }
                if(fail && season==Season)
                {
                    state.wins=Math.Max(0,Wins-1);
                    state.score=Math.Max(0,Score-FlowGame.MonthlyLeaderboardScore(p.DifficultyIndex,p.playCount));
                }
                state.pending.Remove(p);
                state.recent.Add(p.runId);
                if(state.recent.Count>2048)state.recent.RemoveAt(0);
            }
            // A partial snapshot must not overwrite newer optimistic wins.
            if(complete && season==Season && !state.pending.Exists(p=>p.seasonId==season) &&
               reply.score>=0 && reply.wins>=0)
            {
                state.score=reply.score;
                state.wins=reply.wins;
            }
            Save();
        }
    }

    public sealed partial class FlowGame
    {
        MonthlyPassQueue monthlyPasses;
        string monthlyRunId,monthlyRunOwner;
        double nextMonthlyFlush;

        string PassOwner => !QaSandboxActive && LeaderboardBackend is IMonthlyPassBackend ? MonthlyOwner() : null;
        static string PassKeyFor(string owner) => "FLow.Monthly.Pass.v1."+Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(owner));
        string AttemptKey(string key) => string.IsNullOrWhiteSpace(monthlyRunOwner)?key:PassKeyFor(monthlyRunOwner)+"."+key;

        void SelectPassOwner()
        {
            var owner=PassOwner;
            if(string.IsNullOrWhiteSpace(owner))owner=null;
            if(monthlyPasses?.Owner==owner)return;
            monthlyPasses?.CancelFlight();
            monthlyPasses=owner==null?null:new MonthlyPassQueue(owner,PassKeyFor(owner));
        }

        void TickMonthlyPasses()
        {
            if(QaSandboxActive || Time.realtimeSinceStartupAsDouble<nextMonthlyFlush)return;
            nextMonthlyFlush=Time.realtimeSinceStartupAsDouble+.5;
            if(monthlyPasses?.Owner!=PassOwner || playing)RefreshMonthlyLeaderboard();
            if(monthlyPasses==null || !(LeaderboardBackend is IMonthlyPassBackend backend))return;
            try
            {
                monthlyPasses.Flush(backend,DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                    Application.internetReachability!=NetworkReachability.NotReachable);
                if(monthlyPasses.Season==MonthlySeason)
                {
                    MonthlyScore=monthlyPasses.Score;
                    MonthlyWins=monthlyPasses.Wins;
                }
            }
            catch(Exception e){Debug.LogWarning("Monthly sync unavailable: "+e.GetType().Name);}
        }

        void QueueMonthlyWin(int attempt)
        {
            if(!(LeaderboardBackend is IMonthlyPassBackend backend) || monthlyPasses==null ||
               monthlyRunOwner!=monthlyPasses.Owner || Application.internetReachability==NetworkReachability.NotReachable)return;
            try
            {
                if(!backend.IsOnline || backend.OwnerUid!=monthlyRunOwner)return;
                const string installKey="FLow.Monthly.Install";
                string installation=PlayerPrefs.GetString(installKey,"");
                if(string.IsNullOrEmpty(installation))
                {
                    installation=Guid.NewGuid().ToString("N");
                    PlayerPrefs.SetString(installKey,installation);
                }
                var pass=new PendingLevelPass
                {
                    runId=monthlyRunId, ownerUid=monthlyRunOwner, seasonId=MonthlySeason,
                    levelId=(level?.database??"A")+"_level_"+levelNumber.ToString("D3"),
                    completedLevel=levelNumber,lifetimeLevelsCompleted=RankedLevel,
                    difficulty=PendingLevelPass.WireDifficulty(Difficulty),playCount=attempt,installationId=installation,
                    completedAtUnixMilliseconds=MonthlyNowMs,
                    appVersion=Application.version,platform=Application.platform.ToString(),
                    country=MonthlyLeaderboardCountryConfig.NormalizeCountryCode(backend.Country),
                    countryBucket=string.IsNullOrEmpty(backend.CountryBucket)
                        ? MonthlyLeaderboardCountryConfig.GetCountryBucket(backend.Country)
                        : backend.CountryBucket
                };
                if(monthlyPasses.Enqueue(pass,true))
                {
                    MonthlyScore=monthlyPasses.Score;
                    MonthlyWins=monthlyPasses.Wins;
                    nextMonthlyFlush=0;
                }
            }
            catch(Exception e){Debug.LogWarning("Monthly pass unavailable: "+e.GetType().Name);}
        }
    }
}
