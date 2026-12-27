using System;
using System.Collections.Generic;
using UnityEngine;

namespace FLow
{
    // Packaged data and offline assumptions are separate in Resources/Flow/Events/Schedule.
    [Serializable] internal sealed class LiveSchedule
    {
        [Serializable] internal class Window
        {
            public int levelShow, durationHours, season;
            public string startTime, endTime, deepLinkURL;
            public bool liveOpsEnable, useDeepLink;
            public long Start => DateTimeOffset.Parse(startTime).ToUnixTimeSeconds();
            public long End => DateTimeOffset.Parse(endTime).ToUnixTimeSeconds();
        }
        [Serializable] internal class Card { public string title; public int stars; }
        [Serializable] internal class Item { public int type, amount; }
        [Serializable] internal class Step { public int score; public Item[] prizes; }
        [Serializable] internal class Rules
        {
            public int rushLevel, rushWins, rushSeconds, retrySeconds, remindSeconds, rushFund;
            public int offerHours;
            [Serializable] public class RaceTable { public int[] counts; }
            public RaceTable[] rushTables;
            public bool showPreviewEvents;
        }
        [Serializable] internal class CannonSettings
        {
            public float factorPixelBreak,delayAppear,delayLoading,delayFire,delayBetweenFire,delayDisappear,speed,shakeDuration,positionStrength;
            public int vibrato;
        }
        public CannonSettings cannon;
        public Window treeTopClimbEvent, cardCollectionLiveOps, foodStreakEvent;
        public Card[] cards;
        public int[] duplicateTicketsByStars;
        internal int DuplicateTickets(int index)=>duplicateTicketsByStars[cards[index].stars-1];
        public Step[] steps;
        [Serializable] internal class SpinEntry
        {
            public string id,key;
            public int group, type, amount, card, enabled, quantity, weight;
        }
        [Serializable] internal class Pool { public string id; public int repeat; public int[] order; public SpinEntry[] entries; }
        [Serializable] internal class Wheel
        {
            public int[] prices;
            public int passes;
            public float step, slowdown;
            public Pool[] pools;
        }
        public Wheel spin;
        public Rules simulation;
    }

    [Serializable] internal class AlbumState
    {
        public int packs,tokens,cardWins,sets,spinMask,spinPool,spins;
        public bool albumPrize,albumTutorial,hasExpiredAlbum;
        public int expiredAlbumSeason;
        public List<PendingAlbumPack> pendingDraws;
        public bool revealingPack;
        public PendingAlbumPack activePack;
        public long owned,unseenCards;
        // Cross-season trophy record (mirrors ownedAlbumCardIds in 0.68, never wiped on season rollover).
        public List<string> ownedAlbumCardIds;
        public int albumCosmetics;
        public bool HasCosmetic(int id)=>(albumCosmetics&(1<<id))!=0;
        public int dropSeasonId;
        public int dropLevel,dropAttempts,dropTimes;
        public bool dropBanned,dropReady,dropAwaitingStart;
        public int[] cardMisses;
        public List<PendingAlbumPack> pendingPacks;
        public string cardReceipt, spinReceipt;
        public long spinRevision;
        public int spinCycle;
        public int[] spinStock;
        public List<SpinRecord> spinHistory;
    }

    [Serializable] internal sealed class LiveProgress : AlbumState
    {
        [Serializable] public class Season
        {
            public string month;
            public int score,place,prize;
            public bool collected;
        }
        public List<Season> seasons=new List<Season>();
        public int offerChoice;
        public long kitEnd,pickEnd;
        public int treeSeen,treePending;
        public bool treeTutorial,treeFly;
        public int raceTableId;
        public long remindAt;
        public bool racePaid,raceExpired,raceTutorial;
        public int raceFrom;
        public long treeEnd, rushEnd, retryAt, previewEnd, offersEnd;
        public int altitude, claimed, rush, streak, offers;
        public bool raceNotice, joined, rushPrize, inAttempt, climbAttempt, raceAttempt, cardAttempt;
        public string receipt, previousMonth;
        public int surveyAnswer;
        public int thanksgivingMask;
        public int shownOfferSteps;
        public int previousScore, previousPlace, monthlyPrize;
        public bool Has(int i) => (owned & (1L << i)) != 0;
        public int Count(int start=0,int length=54)
        {
            int n=0;
            for (int i=start;i<start+length;i++) if (Has(i)) n++;
            return n;
        }
        // RID 12363 references set IDs "3", then "1","2","3", and adds one day.
        public void OpenAlbumOffers(long now)
        {
            if(kitEnd==0 && Count(18,9)>=6)kitEnd=now+86400;
            if(pickEnd==0 && Count(0,27)==27)pickEnd=now+86400;
        }
        public void EnsureOwnedTrophy(int index)
        {
            ownedAlbumCardIds ??= new List<string>();
            string trophyId = dropSeasonId + ":" + (index + 1);
            if (!ownedAlbumCardIds.Contains(trophyId)) ownedAlbumCardIds.Add(trophyId);
        }
        public int Collect(int index, int duplicateTokens)
        {
            EnsureOwnedTrophy(index);
            if (Has(index)) { tokens+=duplicateTokens; return duplicateTokens; }
            owned |= 1L << index;
            unseenCards |= 1L << index;
            OpenAlbumOffers(FlowGame.EventNow);
            return 0;
        }
    }

    public sealed partial class FlowGame
    {
        const string LiveKey="FLow.Events.v1";
        internal LiveProgress Live { get; private set; }
        internal LiveSchedule Schedule { get; private set; }
        internal LiveSchedule.Rules Rules => Schedule.simulation;
        internal static long EventNow => UtcSeconds + (RemoteConfig?.ServerTimeOffsetSeconds ?? 0L);
        internal bool CanRace => highestLevel>=Rules.rushLevel || Live.rushPrize || Live.joined;
        internal int RaceRemaining => Rules.rushTables[Live.raceTableId-1].counts[Mathf.Clamp(Live.rush,0,Rules.rushWins)];
        internal int RaceGold => Mathf.RoundToInt((float)Rules.rushFund/RaceRemaining);
        internal bool RaceReminderDue(long now) => CanRace && !Live.joined && !Live.rushPrize && !Live.racePaid &&
            !Live.raceExpired && now>=Live.retryAt && now>=Live.remindAt && now<Live.rushEnd && Difficulty==0;
        internal bool CanClimb => highestLevel>=Schedule.treeTopClimbEvent.levelShow &&
            (Rules.showPreviewEvents || Schedule.treeTopClimbEvent.liveOpsEnable && EventNow>=Schedule.treeTopClimbEvent.Start);
        bool AlbumPreview => TestMode && Rules.showPreviewEvents;
        internal bool AlbumWindow(long now)
        {
            var w=Schedule.cardCollectionLiveOps;
            return w.season>=Live.dropSeasonId && (!Live.hasExpiredAlbum || w.season>Live.expiredAlbumSeason)
                && w.End>w.Start && (AlbumPreview || now>=w.Start && now<w.End);
        }
        internal bool CanCollect => highestLevel>=Schedule.cardCollectionLiveOps.levelShow && AlbumWindow(EventNow);
        internal long AlbumEnd => AlbumPreview && Live.previewEnd>0 ? Live.previewEnd : Schedule.cardCollectionLiveOps.End;

        internal string PendingLink {get; private set;}
        void OnEnable()
        {
            Application.deepLinkActivated+=ReceiveEventLink;
            ReceiveEventLink(Application.absoluteURL);
        }
        void OnDisable() => Application.deepLinkActivated-=ReceiveEventLink;
        void ReceiveEventLink(string link)
        {
            if(link=="foodhunt://event/foodrush" || link=="foodhunt://event/christmas") PendingLink=link;
        }
        internal string ConsumeLink()
        {
            string link=PendingLink;
            PendingLink=null;
            return link;
        }

        void InitEvents()
        {
            cardDrop=JsonUtility.FromJson<CardDropConfig>(Resources.Load<TextAsset>("Flow/Events/CardDrop").text);
            packCatalog=JsonUtility.FromJson<PackCatalog>(Resources.Load<TextAsset>("Flow/Events/CardPacks").text);
            packCatalog.Bind();
            albumRewards=JsonUtility.FromJson<AlbumRewards>(Resources.Load<TextAsset>("Flow/Events/AlbumRewards068").text);
            Schedule=JsonUtility.FromJson<LiveSchedule>(Resources.Load<TextAsset>("Flow/Events/Schedule").text);
            Live=JsonUtility.FromJson<LiveProgress>(PlayerPrefs.GetString(LiveKey,"{}")) ?? new LiveProgress();
            Live.seasons ??= new List<LiveProgress.Season>();
            Live.ownedAlbumCardIds ??= new List<string>();
            for(int i=0;i<54;i++) if(Live.Has(i)) Live.EnsureOwnedTrophy(i);
            if(CanRace && !Live.rushPrize && Live.retryAt<=EventNow && (Live.raceExpired || Live.rushEnd>0 && EventNow>=Live.rushEnd)){PrepareRace(EventNow+Rules.rushSeconds);SaveEvents();}
            RecoverSpin();
            RecoverAlbumClaim();
            OpenedPack=null;
            if(RepairAlbumQueue())SaveEvents();
            if(Live.dropSeasonId==Schedule.cardCollectionLiveOps.season)
            {
                int old=Live.albumCosmetics;
                if((Live.sets&8)!=0)Live.albumCosmetics|=1<<11;
                if((Live.sets&32)!=0)Live.albumCosmetics|=1<<26;
                if(Live.albumPrize)Live.albumCosmetics|=1<<12;
                long kit=Live.kitEnd,pick=Live.pickEnd;
                if(CanCollect)Live.OpenAlbumOffers(EventNow);
                if(old!=Live.albumCosmetics || kit!=Live.kitEnd || pick!=Live.pickEnd)SaveEvents();
            }
            RefreshEvents();
            if (Live.inAttempt) EndAttempt(false);
        }

        void SaveEvents()
        {
            PlayerPrefs.SetString(LiveKey,JsonUtility.ToJson(Live));
            PlayerPrefs.Save();
        }

        // CardCollectionStorage.StartNewSeason (RID 12691). Preview extensions keep the same ID.
        bool RefreshAlbumSeason()
        {
            int season=Schedule.cardCollectionLiveOps.season;
            var window=Schedule.cardCollectionLiveOps;
            if(!AlbumPreview && season>=Live.dropSeasonId && window.End>window.Start && EventNow>=window.End &&
                (!Live.hasExpiredAlbum || Live.expiredAlbumSeason<season))
            {
                Live.hasExpiredAlbum=true;
                Live.expiredAlbumSeason=season;
                Live.dropReady=Live.dropAwaitingStart=Live.cardAttempt=false;
                return true;
            }
            // TryEnableSeason (RID 12692) accepts the same season once the window is active again.
            if(Live.hasExpiredAlbum && Live.expiredAlbumSeason==season && Live.dropSeasonId==season &&
                EventNow>=window.Start && EventNow<window.End)
            {
                Live.hasExpiredAlbum=false;
                Live.expiredAlbumSeason=0;
                return true;
            }
            if(!CanCollect || Live.dropSeasonId>=season || !RecoverSpin() || !RecoverAlbumClaim())return false;
            PlayerPrefs.SetString(LiveKey+".previousAlbum",JsonUtility.ToJson(Live));
            Live.dropSeasonId=season;
            Live.hasExpiredAlbum=false;
            Live.expiredAlbumSeason=0;
            Live.owned=Live.unseenCards=Live.previewEnd=0;
            Live.offers&=~(32|64|128|256);
            Live.offerChoice=0;
            Live.kitEnd=Live.pickEnd=0;
            Live.tokens=Live.packs=Live.cardWins=Live.sets=0;
            Live.albumPrize=Live.cardAttempt=false;
            Live.pendingPacks=Live.pendingDraws=null;
            Live.revealingPack=Live.albumTutorial=false;
            Live.activePack=null;
            Live.cardMisses=null;
            Live.dropLevel=Live.dropAttempts=Live.dropTimes=0;
            Live.dropBanned=Live.dropReady=Live.dropAwaitingStart=false;
            Live.spinCycle=Live.spinPool=Live.spinMask=Live.spins=0;
            Live.spinStock=null;
            Live.spinHistory=null;
            // Preserve the monotonic journal revision across seasons.
            Live.cardReceipt=Live.spinReceipt=null;
            OpenedPack=null;
            VictoryCard=-1;
            VictoryTickets=0;
            return true;
        }

        internal void RefreshEvents()
        {
            long now=EventNow;
            bool dirty=RefreshAlbumSeason();
            if (CanClimb && now>=Live.treeEnd)
            {
                Live.treeEnd=ClimbEnd(now,Schedule.treeTopClimbEvent.Start,
                    3600L*Schedule.treeTopClimbEvent.durationHours,Live.treeEnd==0);
                Live.climbAttempt=Live.treeFly=false;
                Live.altitude=Live.claimed=Live.treeSeen=Live.treePending=0;
                dirty=true;
            }
            if (RefreshRace(now)) dirty=true;
            if (AlbumPreview && CanCollect && (now>=AlbumEnd || now<Schedule.cardCollectionLiveOps.Start && Live.previewEnd==0))
            {
                // A local preview keeps the supplied catalog available after the packaged dates.
                Live.previewEnd=now+Schedule.cardCollectionLiveOps.End-Schedule.cardCollectionLiveOps.Start;
                dirty=true;
            }
            if (HomeUnlocked && Live.offersEnd==0)
            {
                Live.offersEnd=now+Rules.offerHours*3600L;
                dirty=true;
            }
            if (dirty) SaveEvents();
        }

        // Stored IDs start at one. Older saves have no table ID.
        void PrepareRace(long end)
        {
            Live.rushEnd=end;
            Live.raceExpired=false;
            Live.raceFrom=0;
            Live.raceTableId=UnityEngine.Random.Range(0,Rules.rushTables.Length)+1;
            Live.rush=0;
            Live.joined=Live.raceAttempt=Live.racePaid=Live.raceNotice=false;
            Live.retryAt=Live.remindAt=0;
        }
        bool RefreshRace(long now)
        {
            if(!CanRace || Live.raceExpired)return false;
            if(Live.rushPrize || Live.joined || Live.retryAt>now)
            {
                if(Live.raceTableId<1 || Live.raceTableId>Rules.rushTables.Length)
                {
                    Live.raceTableId=UnityEngine.Random.Range(0,Rules.rushTables.Length)+1;
                    if(Live.rushPrize)Live.rush=Rules.rushWins;
                    return true;
                }
                if(Live.rushPrize)return false;
            }
            if(Live.retryAt>now && Live.raceTableId>0)return false;
            if(Live.raceTableId==0)PrepareRace(now+Rules.rushSeconds);
            else if(now>=Live.rushEnd)
            {
                Live.raceExpired=true;
                Live.raceAttempt=Live.joined=Live.raceNotice=Live.racePaid=false;
                Live.rush=0;
                Live.retryAt=0;
            }
            else if(Live.retryAt>0)
                PrepareRace(Live.rushEnd);
            else return false;
            return true;
        }
        internal void FinishRaceTutorial()
        {
            Live.raceTutorial=true;
            SaveEvents();
        }
        internal void MarkRaceShown()
        {
            Live.raceNotice=false;
            if(Live.rushPrize)
            {
                int amount=RaceGold;
                Live.rushPrize=false;
                Live.racePaid=true;
                AddPassGold(amount);
                Live.receipt="Food Rush  +"+amount+" gold";
            }
            else if(!Live.joined && !Live.racePaid && EventNow>=Live.retryAt)
                Live.remindAt=EventNow+Rules.remindSeconds;
            SaveEvents();
        }

        internal void RaceAction()
        {
            RefreshEvents();
            if(!CanRace || Live.raceExpired || Live.rushPrize || Live.racePaid || Live.joined || EventNow<Live.retryAt)return;
            Live.rush=0;
            Live.joined=true;
            Live.raceNotice=false;
            Live.receipt="Food Rush started";
            SaveEvents();
        }
        void FailRace(long at)
        {
            Live.raceNotice=true;
            Live.joined=Live.raceAttempt=false;
            Live.rush=0;
            Live.retryAt=at+Rules.retrySeconds;
            Live.receipt="Food Rush ended";
        }
        void BeginAttempt()
        {
            if(Live.inAttempt)return;
            // Scene 2 recreates CardCollectionGameplayController (RID 12368) on replay too.
            dropRandom=new System.Random();
            VictoryCard=-1;
            VictoryTickets=0;
            RefreshEvents();
            Live.inAttempt=true;
            Live.raceAttempt=Live.joined;
            Live.climbAttempt=CanClimb;
            Live.cardAttempt=CanCollect && Live.dropSeasonId==Schedule.cardCollectionLiveOps.season;
            if(Live.cardAttempt)
            {
                // A return to Home before GameStart reuses the same prepared result.
                if(!Live.dropAwaitingStart || Live.dropLevel!=levelNumber ||
                    Live.dropSeasonId!=Schedule.cardCollectionLiveOps.season)
                    PrepareCardDrop(levelNumber);
                Live.dropAwaitingStart=true;
            }
            SaveEvents();
        }
        void EndAttempt(bool won,bool skip=false)
        {
            if (!Live.inAttempt) return;
            RefreshEvents();
            Live.inAttempt=false;
            if (!skip)
            {
                Live.streak=won ? Live.streak+1 : 0;
                if (Live.raceAttempt && Live.joined)
                {
                    Live.raceFrom=Live.rush;
                    Live.raceNotice=true;
                    if (!won) FailRace(EventNow);
                    else if (++Live.rush>=Rules.rushWins)
                    {
                        Live.joined=false;
                        Live.rushPrize=Live.raceNotice=true;
                        Live.receipt="Food Rush won!";
                    }
                }
                if (Live.climbAttempt && CanClimb) SettleClimb(won);
                if (won && Live.cardAttempt && CanCollect && Live.dropSeasonId==Schedule.cardCollectionLiveOps.season)
                {
                    Live.cardWins++;
                    if(Live.dropReady)
                    {
                        VictoryCard=DrawLevelCard();
                        if(VictoryCard>=0)
                        {
                            Live.pendingDraws??=new List<PendingAlbumPack>();
                            Live.pendingDraws.Add(new PendingAlbumPack{id="Normal",cards=new[]{VictoryCard},bonuses=new[]{VictoryTickets}});
                        }
                    }
                }
            }
            if(won || skip)Live.dropAwaitingStart=false;
            if(!Live.dropAwaitingStart)Live.dropReady=false;
            Live.cardAttempt=Live.raceAttempt=Live.climbAttempt=false;
            SaveEvents();
        }
        internal string ClimbReward(int i) => string.Join(" + ",Array.ConvertAll(Schedule.steps[i].prizes,
            p=>new Prize(p.type,p.amount).ToString()));

        [Serializable] internal class AlbumRewards
        {
            [Serializable] public class Entry { public int type; public string key; public float value; }
            [Serializable] public class Topic { public int pathID; public Entry[] prizes; }
            public Entry[] grand;
            public Topic[] topics;
        }
        AlbumRewards albumRewards;

        internal void MarkSetViewed(int set)
        {
            if(set<0 || set>=6)return;
            long mask=511L<<(9*set);
            if((Live.unseenCards&mask)==0)return;
            Live.unseenCards&=~mask;
            SaveEvents();
        }

        internal int NextAlbumSet()
        {
            if(!CanCollect || HasCardPresentation)return -1;
            for(int i=0;i<6;i++)
                if((Live.sets&(1<<i))==0 && Live.Count(i*9,9)==9)return i;
            return -1;
        }

        internal bool ClaimAlbum(int set)
        {
            if(!CanCollect || HasCardPresentation || set<0 || set>=6 || Live.Count(set*9,9)!=9 || (Live.sets&(1<<set))!=0)return false;
            var topic=Array.Find(albumRewards.topics,t=>t.pathID==454+set);
            if(topic==null)return false;
            int sets=Live.sets|(1<<set);
            bool final=sets==63 && !Live.albumPrize;
            var prizes=new List<Prize>();
            int unlocks=0;
            void Append(AlbumRewards.Entry[] items)
            {
                foreach(var item in items)
                {
                    int n=(int)item.value;
                    if(n<=0 || n!=item.value)throw new InvalidOperationException("Invalid album reward");
                    switch(item.type)
                    {
                        case 15 when n==26:
                        case 16 when n==11 || n==12: unlocks|=1<<n;break;
                        case 1:case 8:case 9:case 10:case 11:case 17:break;
                        default:throw new InvalidOperationException("Unknown album reward "+item.type);
                    }
                    prizes.Add(new Prize(item.type,n));
                }
            }
            Append(topic.prizes);
            if(final)Append(albumRewards.grand);
            return CommitAlbumClaim(prizes,sets,unlocks,final);
        }
        internal LiveSchedule.Pool CurrentPool => Schedule.spin.pools[Live.spinPool];
        internal int SpinPrice => Schedule.spin.prices[Math.Min(Live.spins,Schedule.spin.prices.Length-1)];
    }
}
