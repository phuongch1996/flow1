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
        public string luckySpinId;
        public int spinContentRevision;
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
        public long spinRevision,serverRevision;
        public int spinSchema,spinContentRevision;
        public string luckySpinId,activeRewardPoolId;
        public SpinPoolLayout[] spinLayouts;
        public string[] completedOneTimeRewardPoolIds;
        public int[] spinPrices;
        public int spinCycle;
        public int[] spinStock;
        public List<SpinRecord> spinHistory;
    }

    internal enum FoodRushState { Deactive=0, ReadyToJoin=1, Failed=2, Win=3, Joined=4, Expired=5 }

    [Serializable] internal sealed class LiveProgress : AlbumState
    {
        [Serializable] public class Season
        {
            public string month;
            public int score,place,prize;
            public string ownerUid, rewardRequestId;
            public bool finalized, preview;
            public LeaderboardRewardStatus rewardState;
            public string requestToken,error;
            public bool awaitingPresentation;
            public int[] walletBefore,walletAfter;
            public bool collected;
        }
        public List<Season> seasons=new List<Season>();
        public int offerChoice;
        public string pendingSpinPopup;
        public long kitEnd,pickEnd;
        public bool albumEnabled;
        public long albumStartUtc,albumEndUtc;
        public int treeSeen,treePending;
        public int treeOwed;
        public FlowGame.ClimbGrant treeGrant;
        public int[] treeHeldCoins;
        public long[] treeHeldSeconds;
        public long treeScheduleStart;
        public int treeScheduleHours;
        public bool treeTutorial,treeFly;
        public int raceTableId;
        public long remindAt;
        public bool racePaid,raceTutorial;
        public FoodRushState rushState;
        public int rushSaveVersion,foodRushPassCount;
        [Serializable] sealed class OldRace { public bool joined=false,raceExpired=false; }
        internal static LiveProgress Decode(string json)
        {
            var state=JsonUtility.FromJson<LiveProgress>(json);
            if(state!=null && state.rushSaveVersion==0)
            {
                var prior=JsonUtility.FromJson<OldRace>(json);
                state.MigrateRush(prior.joined,prior.raceExpired);
            }
            return state;
        }
        public bool joined=>rushState==FoodRushState.Joined;
        public bool raceExpired=>rushState==FoodRushState.Expired;
        internal void MigrateRush(bool legacyJoined=false,bool legacyExpired=false)
        {
            if(rushSaveVersion!=0)return;
            rushState=rushPrize || racePaid ? FoodRushState.Win :
                legacyExpired ? FoodRushState.Expired : retryAt>0 ? FoodRushState.Failed :
                legacyJoined ? FoodRushState.Joined : rushEnd>0 ? FoodRushState.ReadyToJoin : FoodRushState.Deactive;
            rushSaveVersion=1;
        }
        [Serializable] internal sealed class PlayerGraphicData
        {
            public int avatarId;
            public bool isFailed,isMainPlayer;
        }
        public PlayerGraphicData[] playerGraphicDatas;
        public bool hasLevelPassed,hasLevelFailed,racePresenting;
        public int raceFrom,raceBeforeMask;
        public long treeEnd, rushEnd, retryAt, previewEnd, offersEnd;
        public int altitude, claimed, rush, streak, offers;
        public bool raceNotice, rushPrize, inAttempt, climbAttempt, raceAttempt, cardAttempt;
        public string receipt, previousMonth;
        public int surveyAnswer;
        public int thanksgivingMask;
        public int shownOfferSteps;
        // Exact 0.68 OfferData & UserProfile commercial offer fields (RID 6821, 13579, 10654, 14209).
        public int lastOfferDay;
        public int openHomeCount;
        public bool isInterShown;
        public bool isNoAdsCoinShown;
        public long noAdsCdEnd;
        public bool isStarterPackShown;
        public long starterCdEnd;
        public bool isStarterClaimed;
        public int speedUpPackVersion;
        public bool isSpeedUpPackShown;
        public bool isSpeedUpPackClaimed;
        public long speedUpCdStart;
        public bool isThanksGivingShown;
        public long thanksGivingCdStart;
        public long thanksGivingCdEnd;
        public int currFailOffer;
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
        static IFlowRemoteConfigService clockSource;
        static long clockOffset,clockEpoch;
        static double clockStart;
        internal static long EventNow
        {
            get
            {
                var source=RemoteConfig;
                if(source==null || source is IFlowEventClockStatus status && !status.IsTimeReady)
                {
                    clockSource=null;
                    return UtcSeconds;
                }
                try
                {
                    long offset=source.ServerTimeOffsetSeconds;
                    if(clockSource!=source || offset!=clockOffset)
                    {
                        long utc=UtcSeconds;
                        if(offset < -utc || offset>253402300799L-utc){clockSource=null;return utc;}
                        clockStart=Time.realtimeSinceStartupAsDouble;
                        clockEpoch=utc+offset;
                        clockOffset=offset;
                        clockSource=source;
                    }
                }
                catch(Exception){if(clockSource!=source)return UtcSeconds;}
                return clockEpoch+(long)Math.Max(0,Time.realtimeSinceStartupAsDouble-clockStart);
            }
        }
        internal static DateTime EventUtc => DateTimeOffset.FromUnixTimeSeconds(EventNow).UtcDateTime;

        const string LiveMirror=LiveKey+".mirror", SettingsKey=LiveKey+".settings";
        // Local adapter schema + native 0.68 RemoteConfigKey JSON parser. Never replace bundled catalogs with partial JSON.
        [Serializable] internal sealed class EventSettings
        {
            public int revision;
            public LiveSchedule.Window treeTopClimbEvent,cardCollectionLiveOps,foodStreakEvent;
        }
        const string AlbumSettingsKey=SettingsKey+".album";
        const string FoodSettingsKey=SettingsKey+".food";
        const string PreviousAlbumKey=LiveKey+".previousAlbum";
        // FoodRushManager..cctor (RID 3665): levelStartLiveOps = 61, useDeeplink = true.
        internal const bool FoodRushUseDeepLink = true;
        bool configuredTree,configuredAlbum,configuredFood;
        static bool ValidUtcWindowStamp(string value)=>!string.IsNullOrEmpty(value) && value.EndsWith("Z",StringComparison.Ordinal) &&
            DateTimeOffset.TryParse(value,System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None,out _);
        static EventSettings ParseAlbumSettings(string raw)
        {
            if(string.IsNullOrWhiteSpace(raw))return null;
            try
            {
                var cfg=JsonUtility.FromJson<EventSettings>(raw);
                var w=cfg?.cardCollectionLiveOps;
                if(w==null || cfg.revision<1 || !raw.Contains("\"season\"") || w.season<0 || w.levelShow<1 ||
                    !ValidUtcWindowStamp(w.startTime) || !ValidUtcWindowStamp(w.endTime) || w.End<=w.Start)return null;
                return cfg;
            }
            catch(ArgumentException){return null;}
        }
        static LiveSchedule.Window ParseDirectAlbumWindow(string raw)
        {
            if(string.IsNullOrWhiteSpace(raw) || !raw.Contains("\"season\""))return null;
            try
            {
                var w=JsonUtility.FromJson<LiveSchedule.Window>(raw);
                if(w==null || w.season<0 || w.levelShow<1 ||
                    !ValidUtcWindowStamp(w.startTime) || !ValidUtcWindowStamp(w.endTime) || w.End<=w.Start)return null;
                return w;
            }
            catch(ArgumentException){return null;}
        }
        static LiveSchedule.Window ParseDirectDurationWindow(string raw)
        {
            if(string.IsNullOrWhiteSpace(raw) || !raw.Contains("\"liveOpsEnable\""))return null;
            try
            {
                var w=JsonUtility.FromJson<LiveSchedule.Window>(raw);
                if(w==null || w.levelShow<1 || w.durationHours<1 || !ValidUtcWindowStamp(w.startTime))return null;
                return w;
            }
            catch(ArgumentException){return null;}
        }
        static EventSettings ParseFoodSettings(string raw)
        {
            if(string.IsNullOrEmpty(raw))return null;
            try
            {
                var value=JsonUtility.FromJson<EventSettings>(raw);
                var f=value?.foodStreakEvent;
                if(f==null || !raw.Contains("\"liveOpsEnable\"") || value.revision<1 || f.levelShow<1 || f.durationHours<1 ||
                    !ValidUtcWindowStamp(f.startTime))return null;
                return value;
            }
            catch(ArgumentException){return null;}
        }
        static EventSettings ParseSettings(string raw)
        {
            if(string.IsNullOrEmpty(raw))return null;
            try
            {
                var value=JsonUtility.FromJson<EventSettings>(raw);
                var tree=value?.treeTopClimbEvent;
                if(tree==null || !raw.Contains("\"liveOpsEnable\"") || value.revision<1 || tree.levelShow<1 || tree.durationHours<1 ||
                    !ValidUtcWindowStamp(tree.startTime))return null;
                return value;
            }
            catch(ArgumentException){return null;}
        }
        void LoadEventSettings()
        {
            var selected=ParseSettings(PlayerPrefs.GetString(SettingsKey,""));
            var album=ParseAlbumSettings(PlayerPrefs.GetString(AlbumSettingsKey,""));
            var foodCfg=ParseFoodSettings(PlayerPrefs.GetString(FoodSettingsKey,""));
            LiveSchedule.Window directTree=null,directAlbum=null,directFood=null;
            try
            {
                if(RemoteConfig!=null)
                {
                    if(RemoteConfig.TryGetString("flow_events_v1",out var raw))
                    {
                        var candidate=ParseAlbumSettings(raw);
                        if(candidate!=null && (album==null || candidate.revision>album.revision) &&
                            candidate.cardCollectionLiveOps.season>=(album?.cardCollectionLiveOps.season??Schedule.cardCollectionLiveOps.season))
                        {
                            album=candidate;
                            PlayerPrefs.SetString(AlbumSettingsKey,JsonUtility.ToJson(album));
                            PlayerPrefs.Save();
                        }
                        var next=ParseSettings(raw);
                        if(next!=null && (selected==null || next.revision>selected.revision))
                        {
                            selected=next;
                            PlayerPrefs.SetString(SettingsKey,raw);
                            PlayerPrefs.Save();
                        }
                        var nextFood=ParseFoodSettings(raw);
                        if(nextFood!=null && (foodCfg==null || nextFood.revision>foodCfg.revision))
                        {
                            foodCfg=nextFood;
                            PlayerPrefs.SetString(FoodSettingsKey,JsonUtility.ToJson(foodCfg));
                            PlayerPrefs.Save();
                        }
                    }
                    // Also support native 0.68 RemoteConfigKey JSON payloads directly from resources.assets schema.
                    if(RemoteConfig.TryGetString("treeTopClimbEvent",out var treeRaw))
                        directTree=ParseDirectDurationWindow(treeRaw);
                    if(RemoteConfig.TryGetString("foodStreakEvent",out var foodRaw))
                        directFood=ParseDirectDurationWindow(foodRaw);
                    if(RemoteConfig.TryGetString("cardCollectionLiveOps",out var albumRaw))
                    {
                        var w=ParseDirectAlbumWindow(albumRaw);
                        if(w!=null && w.season>=(album?.cardCollectionLiveOps.season??Schedule.cardCollectionLiveOps.season))
                            directAlbum=w;
                    }
                }
            }
            catch(Exception e){Debug.LogWarning("Event settings unavailable: "+e.Message);}
            if(directAlbum!=null)
            {
                configuredAlbum=true;
                Schedule.cardCollectionLiveOps=directAlbum;
            }
            else
            {
                configuredAlbum=album!=null && album.cardCollectionLiveOps.season>=Schedule.cardCollectionLiveOps.season;
                if(configuredAlbum)Schedule.cardCollectionLiveOps=album.cardCollectionLiveOps;
            }
            configuredTree=directTree!=null || selected!=null;
            if(directTree!=null)Schedule.treeTopClimbEvent=directTree;
            else if(selected!=null)Schedule.treeTopClimbEvent=selected.treeTopClimbEvent;
            configuredFood=directFood!=null || foodCfg!=null;
            if(directFood!=null)Schedule.foodStreakEvent=directFood;
            else if(foodCfg!=null)Schedule.foodStreakEvent=foodCfg.foodStreakEvent;
        }
        static LiveProgress ReadProgress()
        {
            foreach(var key in new[]{LiveKey,LiveMirror})
            {
                if(!PlayerPrefs.HasKey(key))continue;
                try
                {
                    var raw=PlayerPrefs.GetString(key,"");
                    if(string.IsNullOrWhiteSpace(raw) || raw.Trim()=="{}")continue;
                    var result=LiveProgress.Decode(raw);
                    if(result==null)continue;
                    if(key==LiveMirror)
                    {
                        PlayerPrefs.SetString(LiveKey,raw);
                        PlayerPrefs.Save();
                    }
                    return result;
                }
                catch(ArgumentException){/* Try the other copy. */}
            }
            return new LiveProgress();
        }
        internal bool CanRace => highestLevel>=Rules.rushLevel || Live.rushPrize || Live.joined;
        internal int FoodRushPassCount=>Live.foodRushPassCount;
        static byte[] rushDifficulties;
        internal int RaceDifficulty
        {
            get
            {
                // flow1 level JSON flattens difficulty to 0. Read 0.68 LevelData.levelTag by TextAsset number.
                rushDifficulties??=Resources.Load<TextAsset>("Flow/Events/RushDifficulty")?.bytes;
                return rushDifficulties!=null && levelNumber>0 && levelNumber<=rushDifficulties.Length ?
                    rushDifficulties[levelNumber-1] : -1;
            }
        }
        internal int RaceRemaining => Rules.rushTables[Live.raceTableId-1].counts[Mathf.Clamp(Live.rush,0,Rules.rushWins)];
        internal int RaceGold => Mathf.RoundToInt((float)Rules.rushFund/RaceRemaining);
        internal bool RaceReminderDue(long now) => CanRace && Live.rushState==FoodRushState.ReadyToJoin &&
            now>=Live.remindAt && now<Live.rushEnd && RaceDifficulty==0;
        // Invoke on the Unity thread after a provider fetch or a server clock correction.
        public void RefreshEventConfiguration()
        {
            if(Schedule==null || Live==null)return;
            clockSource=null;
            LoadEventSettings();
            RefreshEvents();
            RefreshFoodStreak();
            if(ui!=null && !playing)
            {
                RefreshHeartDisplay(true);
                ui.RefreshHomeRewards();
            }
        }

        internal bool CanClimb => highestLevel>=Schedule.treeTopClimbEvent.levelShow &&
            (!(RemoteConfig is IFlowEventClockStatus clock) || clock.IsTimeReady) &&
            (!configuredTree && TestMode && Rules.showPreviewEvents || Schedule.treeTopClimbEvent.liveOpsEnable && EventNow>=Schedule.treeTopClimbEvent.Start);
        bool AlbumPreview => !configuredAlbum && TestMode && Rules.showPreviewEvents;
        bool AlbumClockReady=>RemoteConfig==null ? !configuredAlbum : clockSource==RemoteConfig &&
            (!(RemoteConfig is IFlowEventClockStatus status) || status.IsTimeReady);
        internal bool AlbumWindow(long now)
        {
            var w=Schedule.cardCollectionLiveOps;
            return w.season==Live.dropSeasonId && (!Live.hasExpiredAlbum || w.season>Live.expiredAlbumSeason)
                && w.End>w.Start && (AlbumPreview || now>=w.Start && now<w.End);
        }
        internal bool CanCollect => highestLevel>=Schedule.cardCollectionLiveOps.levelShow &&
            AlbumWindow(EventNow) && (AlbumClockReady || Live.albumEnabled);
        internal long AlbumEnd => AlbumPreview && Live.previewEnd>0 ? Live.previewEnd : Schedule.cardCollectionLiveOps.End;

        internal string PendingLink {get; private set;}
        void OnEnable()
        {
            Application.deepLinkActivated+=ReceiveEventLink;
            ReceiveEventLink(Application.absoluteURL);
        }
        void OnDisable() => Application.deepLinkActivated-=ReceiveEventLink;
        internal bool MatchesAlbumLink(string link)=>!string.IsNullOrEmpty(link) &&
            Schedule?.cardCollectionLiveOps!=null && Schedule.cardCollectionLiveOps.useDeepLink &&
            string.Equals(link,Schedule.cardCollectionLiveOps.deepLinkURL,StringComparison.Ordinal);
        void ReceiveEventLink(string link)
        {
            if(link=="foodhunt://event/foodrush" || link=="foodhunt://event/christmas" || MatchesAlbumLink(link) ||
                (Schedule==null && link?.StartsWith("foodhunt://event/",StringComparison.Ordinal)==true)) PendingLink=link;
        }
        internal void MarkHomeOfferShown(int index)
        {
            if(!TestMode || index<0 || index>6)return;
            Live.shownOfferSteps|=1<<index;
            SaveEvents();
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
            LoadEventSettings();
            Live=ReadProgress();
            long.TryParse(PlayerPrefs.GetString(PassKey+".Life",""),out infiniteUntil);
            ResumeClimbGrants();
            Live.seasons ??= new List<LiveProgress.Season>();
            Live.ownedAlbumCardIds ??= new List<string>();
            for(int i=0;i<54;i++) if(Live.Has(i)) Live.EnsureOwnedTrophy(i);
            if(LoadOrInitRace(EventNow))SaveEvents();
            bool spinRecovered=RecoverSpin();
            if(spinRecovered)RecoverAlbumClaim();
            OpenedPack=null;
            bool queueRepaired=RepairAlbumQueue();
            if(RestoreArchivedTrophies() || queueRepaired)SaveEvents();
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
            if(spinRecovered && !HasSpinJournal && TryPrepareLuckySpin(Live))SaveEvents();
            if (Live.inAttempt) EndAttempt(false);
        }

        void SaveEvents()
        {
            string payload=JsonUtility.ToJson(Live);
            PlayerPrefs.SetString(LiveKey,payload);
            PlayerPrefs.SetString(LiveMirror,payload);
            PlayerPrefs.Save();
        }

        // Never restore a previous season's wallet or grant flags into the active one.
        bool RestoreArchivedTrophies()
        {
            if(!PlayerPrefs.HasKey(PreviousAlbumKey))return false;
            AlbumState old;
            try {old=JsonUtility.FromJson<AlbumState>(PlayerPrefs.GetString(PreviousAlbumKey));}
            catch(ArgumentException){return false;}
            if(old==null || old.dropSeasonId<0 || old.dropSeasonId>=Live.dropSeasonId || (old.owned>>54)!=0)return false;
            var ids=new HashSet<string>(Live.ownedAlbumCardIds);
            int before=ids.Count;
            void Add(string id){if(ids.Add(id))Live.ownedAlbumCardIds.Add(id);}
            for(int i=0;i<54;i++)if((old.owned&(1L<<i))!=0)Add(old.dropSeasonId+":"+(i+1));
            if(old.ownedAlbumCardIds!=null)foreach(string id in old.ownedAlbumCardIds)
            {
                var pair=id?.Split(':');
                if(pair?.Length==2 && int.TryParse(pair[0],out int season) && season>=0 && season<=old.dropSeasonId &&
                    int.TryParse(pair[1],out int card) && card>=1 && card<=54)Add(season+":"+card);
            }
            return ids.Count!=before;
        }

        // RID 12294-12297. A fallback clock can hide an event, never expire or advance it.
        bool RefreshAlbumSeason(long now)
        {
            var window=Schedule.cardCollectionLiveOps;
            int season=window.season;
            if(!AlbumClockReady)
            {
                if(!Live.albumEnabled || (season==Live.dropSeasonId && now>=window.Start && now<window.End))return false;
                Live.albumEnabled=false;
                return true;
            }
            if(highestLevel<window.levelShow || season<Live.dropSeasonId ||
                Live.hasExpiredAlbum && season<Live.expiredAlbumSeason || window.End<=window.Start ||
                !AlbumPreview && now<window.Start)
            {
                bool wasEnabled=Live.albumEnabled;
                Live.albumEnabled=false;
                return wasEnabled;
            }
            if(!AlbumPreview && now>=window.End)
            {
                if(!Live.albumEnabled && Live.hasExpiredAlbum && Live.expiredAlbumSeason==season)return false;
                Live.albumEnabled=false;
                Live.hasExpiredAlbum=true;
                Live.expiredAlbumSeason=season;
                Live.dropReady=Live.dropAwaitingStart=Live.cardAttempt=false;
                return true;
            }
            bool newSeason=season>Live.dropSeasonId;
            if(newSeason)
            {
                if(spinBusy || (HasSpinJournal && !RecoverSpin()) || !RecoverAlbumClaim())return false;
                StartAlbumSeason(season);
            }
            bool changed=newSeason || !Live.albumEnabled || Live.albumStartUtc!=window.Start ||
                Live.albumEndUtc!=window.End || Live.hasExpiredAlbum && Live.expiredAlbumSeason==season;
            if(!changed)return false;
            Live.albumEnabled=true;
            Live.albumStartUtc=window.Start;
            Live.albumEndUtc=window.End;
            Live.previewEnd=0;
            if(Live.expiredAlbumSeason==season)
            {
                Live.hasExpiredAlbum=false;
                Live.expiredAlbumSeason=0;
            }
            return true;
        }

        // RID 12691 creates a new record and copies ownedAlbumCardIds, not pending grants.
        void StartAlbumSeason(int season)
        {
            for(int i=0;i<54;i++)if(Live.Has(i))Live.EnsureOwnedTrophy(i);
            PlayerPrefs.SetString(PreviousAlbumKey,JsonUtility.ToJson(Live));
            PlayerPrefs.Save();
            Live.dropSeasonId=season;
            Live.shownOfferSteps&=~(32|64|128|256);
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
            ResetSpinLayout(Live);
            // Preserve the monotonic journal revision across seasons.
            Live.cardReceipt=Live.spinReceipt=null;
            OpenedPack=null;
            VictoryCard=-1;
            VictoryTickets=0;
        }

        internal void RefreshEvents()
        {
            long now=EventNow;
            bool dirty=RefreshAlbumSeason(now);
            if(Live.treeOwed!=0)ResumeClimbGrants();
            if(CanClimb && Live.treeOwed==0 && RefreshClimbWindow(now))dirty=true;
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
            if (CheckOfferResetNewDay(now)) dirty = true;
            if (UpdateSpeedUpPackActivation(now)) dirty = true;
            if (dirty) SaveEvents();
        }

        // Stored IDs start at one. Older saves have no table ID.
        void PrepareRace(long end)
        {
            Live.rushSaveVersion=1;
            Live.rushState=FoodRushState.ReadyToJoin;
            Live.rushEnd=end;
            Live.raceFrom=Live.raceBeforeMask=0;
            Live.hasLevelPassed=Live.hasLevelFailed=Live.racePresenting=false;
            CreateRushRoster();
            Live.raceTableId=UnityEngine.Random.Range(0,Rules.rushTables.Length)+1;
            Live.rush=0;
            Live.rushPrize=Live.raceAttempt=Live.racePaid=Live.raceNotice=false;
            Live.retryAt=Live.remindAt=0;
        }

        // RID 3642: only a previously persisted Expired state creates a fresh season on load.
        bool LoadOrInitRace(long now)
        {
            bool migrated=Live.rushSaveVersion==0;
            Live.MigrateRush();
            if(Live.raceExpired && CanRace && !Live.rushPrize)
            {
                PrepareRace(now+Rules.rushSeconds);
                return true;
            }
            return migrated;
        }

        bool RefreshRace(long now)
        {
            Live.MigrateRush();
            if(!CanRace)return false;
            bool dirty=Live.rushState!=FoodRushState.Deactive && RepairRushRoster();
            if(Live.rushState!=FoodRushState.Deactive && (Live.raceTableId<1 || Live.raceTableId>Rules.rushTables.Length))
            {
                Live.raceTableId=UnityEngine.Random.Range(0,Rules.rushTables.Length)+1;
                dirty=true;
            }
            switch(Live.rushState)
            {
                case FoodRushState.Deactive:
                    PrepareRace(now+Rules.rushSeconds);
                    return true;
                case FoodRushState.Failed:
                    if(now<Live.retryAt)return dirty;
                    PrepareRace(Live.rushEnd);
                    return true;
                case FoodRushState.ReadyToJoin:
                case FoodRushState.Joined:
                case FoodRushState.Win:
                    // RID 13360 reads saved result flags regardless of the time spent away.
                    if(now<Live.rushEnd || PendingRaceResult)return dirty;
                    Live.rushState=FoodRushState.Expired;
                    Live.raceAttempt=Live.hasLevelPassed=Live.hasLevelFailed=Live.racePresenting=false;
                    Live.raceNotice=Live.rushPrize;
                    return true;
                case FoodRushState.Expired:return dirty;
                default:return dirty;
            }
        }
        internal static readonly int[] RushGraphicCounts={16,13,11,9,7,5,3};
        internal bool PendingRaceResult=>Live.hasLevelPassed || Live.hasLevelFailed;
        internal bool WarnRushExit=>Live!=null && Live.joined && !PendingRaceResult && EventNow<Live.rushEnd;
        void CreateRushRoster()
        {
            Live.playerGraphicDatas=new LiveProgress.PlayerGraphicData[16];
            for(int i=0;i<16;i++)
                Live.playerGraphicDatas[i]=new LiveProgress.PlayerGraphicData{
                    avatarId=UnityEngine.Random.Range(0,27),isMainPlayer=i==0};
        }
        bool RepairRushRoster()
        {
            var list=Live.playerGraphicDatas;
            if(list!=null && list.Length==16)
            {
                bool valid=true;
                for(int i=0;i<16;i++)
                    if(list[i]==null || list[i].isMainPlayer!=(i==0) || list[i].avatarId<0 ||
                        list[i].avatarId>=27 || (i==0 && list[i].isFailed)){valid=false;break;}
                if(valid)return false;
            }
            CreateRushRoster();
            // A legacy save only recorded the step. Reconstruct the old first-N layout once.
            int count=RushGraphicCounts[Mathf.Clamp(Live.rush,0,6)];
            for(int i=count;i<16;i++)Live.playerGraphicDatas[i].isFailed=true;
            return true;
        }
        internal int RushAliveMask
        {
            get
            {
                int mask=0;
                for(int i=0;i<16;i++)if(!Live.playerGraphicDatas[i].isFailed)mask|=1<<i;
                return mask;
            }
        }

        // RID 3783: mark all active entries failed, then restore slot zero and random survivors.
        internal static void SelectRushSurvivors(LiveProgress.PlayerGraphicData[] players,int count,Func<int,int> pick)
        {
            var active=new List<int>(players.Length);
            for(int i=0;i<players.Length;i++)
            {
                if(players[i].isFailed)continue;
                active.Add(i);
                players[i].isFailed=true;
            }
            count=Math.Min(count,active.Count);
            for(int i=0;i<count;i++)
            {
                int slot=i==0?0:pick(active.Count);
                players[active[slot]].isFailed=false;
                active.RemoveAt(slot);
            }
        }

        // Called at the start of JumpToNextStep / ProcessLevelFailed, never from the game result.
        internal void ProcessRaceResult(long now)
        {
            if(!Live.joined || !PendingRaceResult)return;
            RepairRushRoster();
            Live.raceBeforeMask=RushAliveMask;
            Live.raceFrom=Live.rush;
            Live.racePresenting=true;
            bool failed=Live.hasLevelFailed;
            Live.hasLevelPassed=Live.hasLevelFailed=false;
            if(failed)FailRace(now);
            else
            {
                Live.rush=Math.Min(Rules.rushWins,Live.rush+1);
                SelectRushSurvivors(Live.playerGraphicDatas,RushGraphicCounts[Live.rush],n=>UnityEngine.Random.Range(0,n));
                if(Live.rush==Rules.rushWins)
                {
                    Live.rushState=FoodRushState.Win;
                    if(Live.foodRushPassCount<int.MaxValue)Live.foodRushPassCount++;
                    Live.rushPrize=true;
                    Live.receipt="Food Rush won!";
                }
            }
            Live.raceNotice=true;
            SaveEvents();
        }
        internal void FinishRacePresentation(LiveProgress owner,long deadline,int from,int mask)
        {
            if(Live!=owner || Live.rushEnd!=deadline || Live.raceFrom!=from || Live.raceBeforeMask!=mask ||
                !Live.racePresenting || PendingRaceResult)return;
            Live.racePresenting=false;
            Live.raceBeforeMask=0;
            SaveEvents();
        }

        internal void FinishRaceTutorial()
        {
            Live.raceTutorial=true;
            SaveEvents();
        }
        internal void MarkRaceShown()
        {
            ProcessRaceResult(EventNow);
            Live.raceNotice=false;
            if(Live.rushPrize)
            {
                int amount=RaceGold;
                Live.rushPrize=false;
                Live.racePaid=true;
                AddPassGold(amount);
                Live.receipt="Food Rush  +"+amount+" gold";
            }
            else if(Live.rushState==FoodRushState.ReadyToJoin)
                Live.remindAt=EventNow+Rules.remindSeconds;
            SaveEvents();
        }

        internal void RaceAction()
        {
            RefreshEvents();
            if(!CanRace || Live.rushState!=FoodRushState.ReadyToJoin || EventNow>=Live.rushEnd)return;
            Live.rush=0;
            Live.rushState=FoodRushState.Joined;
            Live.raceNotice=false;
            Live.receipt="Food Rush started";
            SaveEvents();
        }
        void FailRace(long at)
        {
            Live.raceNotice=true;
            Live.rushState=FoodRushState.Failed;
            Live.raceAttempt=false;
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
            BeginFoodStreakAttempt();
            Live.raceAttempt=Live.joined && !PendingRaceResult;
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
                    Live.hasLevelPassed=won;
                    Live.hasLevelFailed=!won;
                    Live.raceNotice=true;
                }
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
            bool settleTree=!skip && Live.climbAttempt && CanClimb && EventNow<Live.treeEnd;
            Live.cardAttempt=Live.raceAttempt=Live.climbAttempt=false;
            if(settleTree)SettleClimb(won);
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

        // RID 12411 queues topics first and then the grand prize. Rebuild from saved flags
        // instead of persisting a second list which could disagree after a crash.
        internal const int FinalAlbumReward=6;
        internal int NextAlbumReward()
        {
            if(!CanCollect || Live.dropSeasonId!=Schedule.cardCollectionLiveOps.season ||
                HasCardPresentation || HasSpinPopup || PlayerPrefs.HasKey(AlbumJournalKey) || HasSpinJournal)return -1;
            int topic=NextAlbumSet();
            if(topic>=0)return topic;
            return !Live.albumPrize && Live.Count()==54 ? FinalAlbumReward : -1;
        }

        internal AlbumRewards.Entry[] AlbumItems(int key)=>key==FinalAlbumReward?albumRewards.grand:
            Array.Find(albumRewards.topics,t=>t.pathID==454+key)?.prizes;

        internal bool ClaimAlbum(int set)=>set>=0 && set<FinalAlbumReward && GrantAlbumReward(set);
        internal bool ClaimFinalAlbum()=>GrantAlbumReward(FinalAlbumReward);

        bool GrantAlbumReward(int key)
        {
            if(NextAlbumReward()!=key)return false;
            bool final=key==FinalAlbumReward;
            var itemsToGive=AlbumItems(key);
            if(itemsToGive==null || itemsToGive.Length==0)return false;
            int sets=final?Live.sets:Live.sets|(1<<key);
            var prizes=new List<Prize>();
            int unlocks=0;
            foreach(var item in itemsToGive)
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
            return CommitAlbumClaim(prizes,sets,unlocks,final);
        }
        internal LiveSchedule.Pool CurrentPool => Schedule.spin.pools[Live.spinPool];
        internal int SpinPrice => Live.spins>=0 && Live.spins<12 && Schedule?.spin?.prices?.Length==12 &&
            Schedule.spin.prices[Live.spins]>0 ? Schedule.spin.prices[Live.spins] : int.MaxValue;
        internal bool LoadSpinBoard()=>RecoverSpin() && TryPrepareLuckySpin(Live);
    }
}
