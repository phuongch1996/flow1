using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FLow
{
    // Profiles must refer to the exact ordered snapshot, never inferred from a display name.
    public interface IMonthlyProfiles : IMonthlyStandingsBackend
    {
        bool TryProfile(string owner,string season,MonthlyLeaderboardScope scope,string bucket,
            bool previousTop10,int row,string name,int score,out int avatar,out string country);
    }
    public interface IMonthlyAccess : IMonthlySettlementBackend
    {
        bool FeatureEnabled { get; }
        bool SignedIn { get; }
    }

    // RID 13699-13701. Opening the board never acknowledges a reward.
    internal sealed class RankNoticeState
    {
        string owner,key,seen,active;
        bool opened,eligible;
        internal bool Visible=>eligible && (!opened || (active!=null && active!=seen));
        internal static string Key(string uid)=>"FLow.Monthly.Notice."+Uri.EscapeDataString(uid)+".";
        internal void Refresh(string uid,bool enabled,bool signedIn,bool unlocked,bool waiting,string month)
        {
            if(owner!=uid)
            {
                owner=uid;
                key=string.IsNullOrWhiteSpace(uid)?null:Key(uid);
                opened=key!=null && PlayerPrefs.GetInt(key+"opened")==1;
                seen=key==null?null:PlayerPrefs.GetString(key+"season","");
            }
            eligible=enabled && signedIn && unlocked && key!=null;
            active=eligible && !waiting && MonthlySeasonTime.TryGetCalendarBounds(month,out _,out _)?month:null;
        }
        internal void MarkOpened()
        {
            if(!Visible)return;
            opened=true;
            PlayerPrefs.SetInt(key+"opened",1);
            if(active!=null)PlayerPrefs.SetString(key+"season",seen=active);
            PlayerPrefs.Save();
        }
    }

    public enum LeaderboardTab { Monthly, Master }
    public enum MonthlyLeaderboardScope { World, Country }

    // The authenticated provider owns the country allowlist, aliases and fallback bucket.
    public interface IMonthlyStandingsBackend : IMonthlySettlementBackend
    {
        bool MasterEnabled { get; }
        string Country { get; }
        string GetCountryBucket(string code);
        void RequestSnapshot(string owner,string month,MonthlyLeaderboardScope scope,string bucket,
            bool previousTop10,Action<List<(string name,int score,bool self)>> done);
    }

    // Display data only. Cloud snapshots never authorize wallet changes.
    public interface IMonthlySnapshotCloud
    {
        void ReadSnapshot(string owner,string key,Action<string> done);
        void SaveSnapshot(string owner,string key,string json);
    }

    [Serializable] internal sealed class RankSnapshot
    {
        [Serializable] internal struct Entry { public string name; public int score; public bool self; }
        public string key;
        public long saved;
        public Entry[] rows;
        public static string NormalizeCountryCode(string raw) =>
            MonthlyLeaderboardCountryConfig.NormalizeCountryCode(raw);
        internal static string Key(string uid,string season,string bucket,LeaderboardTab tab,bool world)=>
            "FLow.Snapshot.1."+Uri.EscapeDataString(uid??"")+"|"+season+"|"+tab+"|"+(world?"W":"C"+Uri.EscapeDataString(bucket??""));
    }

    public sealed partial class FlowGame
    {
        internal bool VisibleRankSeason(LiveProgress.Season row)=>RankOwner(row) ||
            (!QaSandboxActive && !row.preview && string.IsNullOrEmpty(row.ownerUid) && string.IsNullOrEmpty(MonthlyOwner()));
        private const string RankKey = "FLow.Rank.Cleared";
        private const string MonthlyScoreKey = "FLow.MonthlyLeaderboard.Score";
        private const string MonthlyWinsKey = "FLow.MonthlyLeaderboard.Wins";
        private const string MonthlyKey = "FLow.MonthlyLeaderboard.Month";
        private const string MonthlyAttemptLevelKey = "FLow.MonthlyLeaderboard.AttemptLevel";
        private const string MonthlyAttemptCountKey = "FLow.MonthlyLeaderboard.AttemptCount";
        private const string LeaderboardTutorialKey = "FLow.Tutorial.Leaderboard";

        // RemoteConfigKey.monthlyLeaderboardEnabled = "true" in resources.assets (0x361d228).
        internal static bool IsMonthlyLeaderboardRemoteEnabled
        {
            get
            {
                try
                {
                    if (RemoteConfig != null && RemoteConfig.TryGetString("monthlyLeaderboardEnabled", out var raw) &&
                        !string.IsNullOrWhiteSpace(raw) && bool.TryParse(raw.Trim(), out bool enabled))
                        return enabled;
                }
                catch (Exception) { }
                return true;
            }
        }

        // LeaderboardConfig (sharedassets1.assets pid 2695):
        // unlockCompletedLevel = 29 -> FirstScoredLevel = 30 (RID 1966), listLimit = 1000,
        // seasonBreakHours = 4, snapshotRefreshSeconds = 900, minimumRefreshSeconds = 5,
        // playerNameMaxCharacters = 12.
        internal const int FirstMonthlyScoredLevel = 30;
        internal const int LeaderboardListLimit = 1000;
        internal const int SeasonBreakHours = 4;
        internal const int SnapshotRefreshSeconds = 900;
        internal const int MinimumRefreshSeconds = 5;
        internal int RankedLevel { get; private set; }
        internal int MonthlyScore { get; private set; }
        internal int MonthlyWins { get; private set; }
        internal int MonthlyAttemptCount { get; private set; }
        internal string MonthlySeason { get; private set; }
        internal bool LeaderboardTutorialSeen => PlayerPrefs.GetInt(LeaderboardTutorialKey, 0) != 0;

        // First 4 hours of each UTC month mirror LeaderboardConfig.seasonBreakHours = 4.
        internal static bool IsLeaderboardSeasonBreak(DateTime utcNow) =>
            utcNow.Day == 1 && utcNow.Hour < SeasonBreakHours;

        // Exact worldRewards table from LeaderboardConfig (sharedassets1.assets pid 2695).
        // Type IDs: 1 = Gold, 8 = Slime Slot, 9 = Slime Pick, 10 = Cosmic Slime (UFO), 11 = Gun Blaster.
        internal static readonly Prize[][] LeaderboardWorldRewards =
        {
            new[] { new Prize(1, 5000), new Prize(8, 3), new Prize(9, 3), new Prize(11, 3), new Prize(10, 3) }, // #1
            new[] { new Prize(1, 3000), new Prize(8, 2), new Prize(9, 2), new Prize(11, 2) },                  // #2
            new[] { new Prize(1, 2000), new Prize(8, 1), new Prize(9, 1), new Prize(11, 1) },                  // #3
            new[] { new Prize(11, 2), new Prize(10, 1) },                                                      // #4
            new[] { new Prize(9, 2), new Prize(11, 1) },                                                       // #5
            new[] { new Prize(9, 2) },                                                                         // #6
            new[] { new Prize(8, 2) },                                                                         // #7
            new[] { new Prize(11, 1) },                                                                        // #8
            new[] { new Prize(9, 1) },                                                                         // #9
            new[] { new Prize(8, 1) },                                                                         // #10
        };

        // MonthlyLeaderboardScoring.GetExpectedScore (RID 2157):
        // difficulty: 0=Normal, 1=Hard, 2=Extreme; attemptCount >= 1.
        internal static int MonthlyLeaderboardScore(int difficulty, int attemptCount)
        {
            if (difficulty < 0 || difficulty > 2)
                throw new ArgumentOutOfRangeException(nameof(difficulty), "Difficulty must be 0, 1, or 2");
            if (attemptCount <= 0) return 0;
            int capped = Math.Min(attemptCount, 4);
            return difficulty switch
            {
                0 => capped == 1 ? 2 : 1,
                1 => Math.Max(2, 5 - capped),
                2 => 7 - capped,
                _ => throw new ArgumentOutOfRangeException(nameof(difficulty))
            };
        }

        // Strict ARM64 RID 2157 entry point that also throws when attemptCount <= 0.
        internal static int MonthlyLeaderboardScoringStrict(int difficulty, int attemptCount)
        {
            if (attemptCount <= 0)
                throw new ArgumentOutOfRangeException(nameof(attemptCount), "Attempt count must be >= 1");
            return MonthlyLeaderboardScore(difficulty, attemptCount);
        }

        internal static Prize[] LeaderboardPrizesForPlace(int place) =>
            place >= 1 && place <= LeaderboardWorldRewards.Length
                ? LeaderboardWorldRewards[place - 1]
                : Array.Empty<Prize>();

        internal static int LeaderboardGoldForPlace(int place)
        {
            int total = 0;
            foreach (var p in LeaderboardPrizesForPlace(place))
                if (p.Type == 1) total += p.Amount;
            return total;
        }

        internal static string LeaderboardRewardSummary(int place)
        {
            var prizes = LeaderboardPrizesForPlace(place);
            if (prizes.Length == 0) return "No reward";
            var parts = new string[prizes.Length];
            for (int i = 0; i < prizes.Length; i++) parts[i] = prizes[i].ToString();
            return string.Join(", ", parts);
        }

        internal static int OfflineRivalScore(string month, int index) =>
            Mathf.Max(2, 60 - index * 5 + (RankSeed(month) % 7));

        internal void MarkLeaderboardTutorialSeen()
        {
            PlayerPrefs.SetInt(LeaderboardTutorialKey, 1);
            PlayerPrefs.Save();
        }

        private void InitializeRank()
        {
            // Old saves have no separate record of consecutive campaign clears.
            RankedLevel = Mathf.Clamp(PlayerPrefs.GetInt(RankKey, highestLevel - 1), 0, FlowLevelRepository.MaxLevel);
            PlayerPrefs.SetInt(RankKey, RankedLevel);
            PlayerPrefs.Save();
            RefreshMonthlyLeaderboard();
        }

        private void RecordRankWin()
        {
            if (levelNumber != RankedLevel + 1) return;
            RankedLevel = levelNumber;
            PlayerPrefs.SetInt(RankKey, RankedLevel);
        }

        private void RecordMonthlyAttemptStart(int level)
        {
            monthlyRunId=Guid.NewGuid().ToString("N");
            monthlyRunOwner=PassOwner;
            int prevLevel = PlayerPrefs.GetInt(AttemptKey(MonthlyAttemptLevelKey), 0);
            int prevCount = PlayerPrefs.GetInt(AttemptKey(MonthlyAttemptCountKey), 0);
            MonthlyAttemptCount = prevLevel == level ? Math.Max(1, prevCount + 1) : 1;
            PlayerPrefs.SetInt(AttemptKey(MonthlyAttemptLevelKey), level);
            PlayerPrefs.SetInt(AttemptKey(MonthlyAttemptCountKey), MonthlyAttemptCount);
        }

        private void RefreshMonthlyLeaderboard()
        {
            SelectPassOwner();
            MonthlyNowMs=ReadMonthlyTime();
            string month=MonthlySeasonTime.IdAt(MonthlyNowMs);
            if(monthlyPasses!=null)
            {
                if(MonthlySeasonTime.TryGetCalendarBounds(monthlyPasses.Season,out _,out long oldEnd) &&
                   MonthlyNowMs>=oldEnd)
                {
                    ArchiveRank(monthlyPasses.Season,monthlyPasses.Score);
                    SaveEvents();
                }
                monthlyPasses.OpenSeason(month);
                MonthlySeason=monthlyPasses.Season;
                MonthlyScore=monthlyPasses.Score;
                MonthlyWins=monthlyPasses.Wins;
                UpdateMonthlyBounds();
                RefreshSeasonResults();
                MonthlyAttemptCount=monthlyRunOwner==monthlyPasses.Owner && PlayerPrefs.GetInt(AttemptKey(MonthlyAttemptLevelKey))==levelNumber
                    ? Math.Max(0,PlayerPrefs.GetInt(AttemptKey(MonthlyAttemptCountKey))) : 0;
                return;
            }
            if (!PlayerPrefs.HasKey(MonthlyKey)) PlayerPrefs.SetString(MonthlyKey, month);
            MonthlySeason = PlayerPrefs.GetString(MonthlyKey, month);
            if(!MonthlySeasonTime.TryGetCalendarBounds(MonthlySeason,out _,out _))
            {
                MonthlySeason=month;
                PlayerPrefs.SetString(MonthlyKey,month);
            }
            if (MonthlySeasonTime.IsLaterMonth(month,MonthlySeason))
            {
                ArchiveRank(MonthlySeason, PlayerPrefs.GetInt(MonthlyScoreKey, 0));
                MonthlySeason = month;
                PlayerPrefs.SetString(MonthlyKey, month);
                PlayerPrefs.SetInt(MonthlyScoreKey, 0);
                PlayerPrefs.SetInt(MonthlyWinsKey, 0);
                SaveEvents();
            }
            RefreshSeasonResults();
            MonthlyScore = Mathf.Max(0, PlayerPrefs.GetInt(MonthlyScoreKey, 0));
            MonthlyWins = Mathf.Max(0, PlayerPrefs.GetInt(MonthlyWinsKey, 0));
            UpdateMonthlyBounds();
            int savedLevel = PlayerPrefs.GetInt(AttemptKey(MonthlyAttemptLevelKey), 0);
            MonthlyAttemptCount = savedLevel == levelNumber ? Math.Max(0, PlayerPrefs.GetInt(AttemptKey(MonthlyAttemptCountKey), 0)) : 0;
        }

        private void RecordMonthlyWin()
        {
            RefreshMonthlyLeaderboard();
            // A clock rollback must not attach a previous month's timestamp to a newer season.
            if(MonthlySeason!=MonthlySeasonTime.IdAt(MonthlyNowMs))return;
            // RID 1966: MonthlyLeaderboardClient.RecordLevelPassedInternal requires level >= 30 and attempt >= 1.
            if (levelNumber < FirstMonthlyScoredLevel || string.IsNullOrEmpty(monthlyRunId) ||
                MonthlyAttemptCount<1 || monthlyRunOwner!=PassOwner)return;
            int attempt=MonthlyAttemptCount;
            if(!QaSandboxActive && LeaderboardBackend is IMonthlyPassBackend)
            {
                QueueMonthlyWin(attempt);
                monthlyRunId=null;
                MonthlyAttemptCount=0;
                PlayerPrefs.SetInt(AttemptKey(MonthlyAttemptCountKey),0);
                return;
            }
            monthlyRunId=null;
            int points = MonthlyLeaderboardScore(Difficulty, attempt);
            MonthlyScore += points;
            MonthlyWins++;
            MonthlyAttemptCount = 0;
            PlayerPrefs.SetInt(MonthlyScoreKey, MonthlyScore);
            PlayerPrefs.SetInt(MonthlyWinsKey, MonthlyWins);
            PlayerPrefs.SetInt(AttemptKey(MonthlyAttemptCountKey), 0);
        }
    }

    public sealed partial class FlowUI
    {
        private const int VisibleRows = 9;
        private Sprite[] rankSkins;
        private readonly List<(string name, int score, bool self)> ranks = new List<(string, int, bool)>();
        private readonly List<Action<int>> rankCells = new List<Action<int>>();
        private RectTransform rankArea, rankList, rankTutorialOverlay;
        private ScrollRect rankScroll;
        private Action<int> currentPlayerRow;
        private Text rankSeason,rankTitle,rankCountdown,rankCupsText;
        RectTransform rankProfile,rankNotice,rankMasterBanner;
        string profileSeason;
        readonly RankNoticeState noticeState=new();
        // Mirrors LeaderboardVirtualList.offsets (RID 14058) and LeaderboardSnapshotLoader refresh clock (RID 13998).
        readonly Dictionary<string, float> rankScrollOffsets = new Dictionary<string, float>(StringComparer.Ordinal);
        readonly Dictionary<string, long> rankLastFetchMs = new Dictionary<string, long>(StringComparer.Ordinal);
        string activeRankScopeKey;

        internal bool ShouldFetchRankSnapshot(string key, long cachedSavedMs, long nowMs, out bool throttled)
        {
            throttled = false;
            if (string.IsNullOrEmpty(key)) return true;
            if (cachedSavedMs > 0 && nowMs - cachedSavedMs < FlowGame.SnapshotRefreshSeconds * 1000L)
                return false;
            if (rankLastFetchMs.TryGetValue(key, out long lastReq) &&
                nowMs - lastReq < FlowGame.MinimumRefreshSeconds * 1000L)
            {
                throttled = true;
                return false;
            }
            return true;
        }

        internal void ResetRankSnapshotClock() => rankLastFetchMs.Clear();

        string CurrentRankScopeKey =>
            $"{rankTab}|{rankScopes[(int)rankTab]}|{historicalMonth ?? ""}";

        void SaveCurrentRankScrollOffset()
        {
            if (!string.IsNullOrEmpty(activeRankScopeKey) && rankList != null && ranks.Count > 0)
                rankScrollOffsets[activeRankScopeKey] = rankList.anchoredPosition.y;
        }
        bool openingRank;
        string openingOwner;
        void RefreshRankNotice(bool acknowledge=false)
        {
            var backend=FlowGame.LeaderboardBackend as IMonthlySettlementBackend;
            var access=backend as IMonthlyAccess;
            string uid=backend?.OwnerUid;
            noticeState.Refresh(uid,!game.QaSandboxActive && (access?.FeatureEnabled??FlowGame.IsMonthlyLeaderboardRemoteEnabled),
                access?.SignedIn??!string.IsNullOrWhiteSpace(uid),game.RankUnlocked,game.MonthlyBreak,game.MonthlySeason);
            if(acknowledge && uid==openingOwner)noticeState.MarkOpened();
            if(rankNotice && rankNotice.gameObject.activeSelf!=noticeState.Visible)
                rankNotice.gameObject.SetActive(noticeState.Visible);
        }
        Button rankUp,rankDown;
        bool quickScrolling;
        float scrollFrom,scrollTarget,scrollStart;
        float MaxRankOffset=>Mathf.Max(0,rankList.rect.height-rankScroll.viewport.rect.height);
        void CancelQuickScroll()=>quickScrolling=false;
        void ScrollToCurrentPlayer()
        {
            if(playerIndex>=0)AnimateToOffset(((playerIndex+.5f)/VisibleRows-.5f)*rankScroll.viewport.rect.height);
        }
        void AnimateToOffset(float target)
        {
            rankScroll.StopMovement();
            scrollFrom=rankList.anchoredPosition.y;
            scrollTarget=Mathf.Clamp(target,0,MaxRankOffset);
            scrollStart=Time.unscaledTime;
            quickScrolling=true;
            if(Mathf.Abs(scrollFrom-scrollTarget)<=.5f)SampleQuickScroll(1);
        }
        void SampleQuickScroll(float elapsed)
        {
            if(!quickScrolling)return;
            float u=1-Mathf.Clamp01(elapsed/.45f);
            rankList.anchoredPosition=new Vector2(0,Mathf.Clamp(Mathf.Lerp(scrollFrom,scrollTarget,1-u*u*u),0,MaxRankOffset));
            if(u<=0)CancelQuickScroll();
            UpdateRankFooter();
        }
        bool profilesReady;
        long displayedSecond=-1;
        void ShowRankProfile(string name,int avatar,string country,int index,int score)
        {
            if(rankProfile)UnityEngine.Object.Destroy(rankProfile.gameObject);
            rankProfile=NewRect("Ranking profile",rankTitle.transform.parent);
            Stretch(rankProfile);
            var dismiss=AddImage(rankProfile,"Dim",new Color(0,0,0,.65f),false);
            Stretch(dismiss.rectTransform);
            dismiss.raycastTarget=true;
            void Hide()=>rankProfile.gameObject.SetActive(false);
            dismiss.gameObject.AddComponent<Button>().onClick.AddListener(Hide);
            var panel=AddImageBox(rankProfile,"Player",.1f,.27f,.9f,.74f,FromHex("FFF0CF"));
            ProfileText(panel,"Name",name,.03f,.79f,.97f,.98f,32);
            var icon=NewRect("Portrait",panel);
            Place(icon,.33f,.46f,.67f,.79f);
            if(avatar==25 || avatar==26)FoodPicture(icon,"Special",SpecialAvatar(avatar),0,0,1,1);
            else new FlowSlimeView(icon,font,"Avatar",false,collectionPreview:true,drawShadow:true)
                .SetSpecies(avatar,FromHex("86E9D1"),false);
            ProfileText(panel,"Result",country+"   #"+(index+1)+"    "+score+" pts",.03f,.30f,.97f,.46f,24);
            AddHomeControl(panel,"Back",null,"Back",.22f,.04f,.78f,.26f,HomeTone.Lime,Hide);
        }
        private int standingsRequest;
        private Text rankSummary;
        private RectTransform pinnedRank;
        private Button worldTabBtn, countryTabBtn;
        // RID 13717 indexes the scope array by the selected tab.
        readonly MonthlyLeaderboardScope[] rankScopes=new MonthlyLeaderboardScope[2];
        bool rankWorldTab
        {
            get=>rankScopes[(int)rankTab]==MonthlyLeaderboardScope.World;
            set=>rankScopes[(int)rankTab]=value?MonthlyLeaderboardScope.World:MonthlyLeaderboardScope.Country;
        }
        LeaderboardTab rankTab;
        string historicalMonth,shownRankOwner,shownBucket;
        Button monthlyButton,masterButton;
        bool shownOnline,shownMaster;
        IMonthlyLeaderboardBackend shownService;
        readonly System.Collections.Concurrent.ConcurrentQueue<Action> standingsReplies=new();
        static string Bucket(IMonthlyLeaderboardBackend service)
        {
            if(service is IMonthlyStandingsBackend api)
            {
                string norm = MonthlyLeaderboardCountryConfig.NormalizeCountryCode(api.Country);
                string custom = api.GetCountryBucket(norm);
                return !string.IsNullOrEmpty(custom) ? custom : MonthlyLeaderboardCountryConfig.GetCountryBucket(norm);
            }
            if (service is IMonthlyPassBackend pass)
                return !string.IsNullOrEmpty(pass.CountryBucket)
                    ? pass.CountryBucket
                    : MonthlyLeaderboardCountryConfig.GetCountryBucket(pass.Country);
            return MonthlyLeaderboardCountryConfig.FallbackBucket;
        }
        void OpenPastRank(string month)
        {
            if(!game.RankUnlocked)return;
            OpenFeature(rankArea);
            openingRank=true;
            openingOwner=(FlowGame.LeaderboardBackend as IMonthlySettlementBackend)?.OwnerUid;
            showRankDetails(false);
            rankTutorialOverlay.gameObject.SetActive(false);
            rankTab=LeaderboardTab.Monthly;
            historicalMonth=month;
            RefreshRankRows();
        }
        private int playerIndex;
        private Action<bool> showRankDetails;

        private void BuildRank()
        {
            var overlay = NewRect("Rank overlay", contentArea);
            Stretch(overlay);
            var dim = AddImage(overlay, "Backdrop", new Color(.12f, .08f, .06f, .67f), false);
            Stretch(dim.rectTransform);
            dim.raycastTarget = true;
            rankArea = NewRect("Rank area", overlay);
            Place(rankArea, .025f, .02f, .975f, .98f);
            var frame = NewRect("Leaderboard", rankArea);
            var fit = frame.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = 492f / 846f;
            rankSkins = new[] {
                RankSurface("FFF473", "FFA42A"), RankSurface("E2F7FF", "8DB1E3"),
                RankSurface("FFD198", "E58C4A"), RankSurface("FFF9EE", "EFDCC5"),
                RankSurface("B4F30B", "53B600")
            };
            AddImageBox(frame, "Rim", 0, 0, 1, 1, FromHex("122F65"));
            var panelBg = AddImageBox(frame, "Panel", .008f, .008f, .992f, .99f, FromHex("2B5595")).GetComponent<Image>();
            var origBg = EventSprite("RankBg");
            if (origBg != null) { panelBg.sprite = origBg; panelBg.color = Color.white; }
            var header = AddImage(frame, "Header", Color.white, false);
            header.sprite = EventSprite("RankTitle") ?? RankSurface("A1C1F0", "4F80C7", 480, 90, 19);
            Place(header.rectTransform, .008f, .88f, .992f, .996f);
            AddImageBox(frame, "Gold trim", .13f, .983f, .87f, .993f, FromHex("FFBD16"));
            var title = ProfileText(frame, "Title", "Leaderboard", .148f, .888f, .852f, .982f, 42);
            rankTitle=title;
            Place(title.rectTransform,.148f,.924f,.852f,.985f);
            rankCountdown=ProfileText(frame,"Monthly countdown","",.14f,.881f,.86f,.924f,19);
            rankCountdown.color=Color.white;
            title.color = FromHex("FFDE39");
            var stroke = title.gameObject.AddComponent<Outline>();
            stroke.effectColor = FromHex("9A4113");
            stroke.effectDistance = new Vector2(2, -2);
            AddIconButton(frame, "Close rank", closeIcon, .854f, .875f, 1, .997f, CloseFeatures);

            var board = NewRect("Monthly standings", frame);
            Place(board, .056f, .022f, .944f, .867f);
            worldTabBtn = AddHomeControl(board, "World tab", null, "World", .02f, .915f, .49f, .995f, HomeTone.Lime, () =>
            {
                SaveCurrentRankScrollOffset();
                rankWorldTab = true;
                RefreshRankRows();
            });
            countryTabBtn = AddHomeControl(board, "Country tab", null, "Country", .51f, .915f, .98f, .995f, HomeTone.White, () =>
            {
                SaveCurrentRankScrollOffset();
                rankWorldTab = false;
                RefreshRankRows();
            });
            monthlyButton=AddHomeControl(board,"Monthly",null,"Monthly",.02f,.915f,.49f,.995f,HomeTone.Lime,()=>{
                SaveCurrentRankScrollOffset();
                rankTab=LeaderboardTab.Monthly;historicalMonth=null;RefreshRankRows();
            });
            masterButton=AddHomeControl(board,"Master",null,"Master",.51f,.915f,.98f,.995f,HomeTone.White,()=>{
                SaveCurrentRankScrollOffset();
                rankTab=LeaderboardTab.Master;historicalMonth=null;RefreshRankRows();
            });
            // SeasonHistoryMaster FX layers (fx_top + fx_flash) rendered behind Master podium header.
            rankMasterBanner = NewRect("MasterFxBanner", board);
            Place(rankMasterBanner, .04f, .73f, .96f, .825f);
            if (Resources.Load<TextAsset>("Flow/Events/RankMasterfx_top") != null)
            {
                var topFx = NewRect("MasterFxTop", rankMasterBanner);
                Stretch(topFx);
                topFx.gameObject.AddComponent<FlowSpinMesh>().Clip("Flow/Events/RankMaster", "fx_top", 720f);
            }
            if (Resources.Load<TextAsset>("Flow/Events/RankMasterfx_flash") != null)
            {
                var flashFx = NewRect("MasterFxFlash", rankMasterBanner);
                Stretch(flashFx);
                flashFx.gameObject.AddComponent<FlowSpinMesh>().Clip("Flow/Events/RankMaster", "fx_flash", 720f);
            }
            rankMasterBanner.gameObject.SetActive(false);
            var viewport = AddImage(board, "Rank viewport", Color.clear, false);
            Place(viewport.rectTransform, 0, .102f, 1, .902f);
            viewport.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();
            rankList = NewRect("Rank rows", viewport.transform);
            rankList.pivot = Vector2.up;
            rankScroll = viewport.gameObject.AddComponent<ScrollRect>();
            rankScroll.viewport = viewport.rectTransform;
            rankScroll.content = rankList;
            rankScroll.horizontal = false;
            rankScroll.movementType = ScrollRect.MovementType.Clamped;
            rankScroll.scrollSensitivity = 45;
            var trigger=viewport.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
            foreach(var type in new[]{UnityEngine.EventSystems.EventTriggerType.BeginDrag,UnityEngine.EventSystems.EventTriggerType.Scroll})
            {
                var entry=new UnityEngine.EventSystems.EventTrigger.Entry{eventID=type};
                entry.callback.AddListener(_=>CancelQuickScroll());
                trigger.triggers.Add(entry);
            }
            pinnedRank = NewRect("Current player", board);
            Place(pinnedRank, 0, 0, 1, .096f);
            currentPlayerRow = BuildRankCell(pinnedRank);
            rankSummary = ProfileText(board, "Your wins", "", 0, 0, 1, .105f, 22);
            rankSummary.color = Color.white;
            rankUp=AddHomeControl(board,"Scroll to top",null,"Top",0,.008f,.14f,.092f,HomeTone.Blue,()=>AnimateToOffset(0));
            rankDown=AddHomeControl(board,"Scroll to bottom",null,"End",.86f,.008f,1,.092f,HomeTone.Blue,()=>AnimateToOffset(MaxRankOffset));
            rankUp.gameObject.SetActive(false);
            rankDown.gameObject.SetActive(false);
            rankScroll.onValueChanged.AddListener(_ => UpdateRankFooter());

            var info = AddImageBox(frame, "Rank details", .056f, .04f, .944f, .85f, FromHex("E0EFFF"));
            ProfileText(info, "Rules", "Monthly Leaderboard (Lv 30+)", .03f, .92f, .97f, .99f, 27);
            rankSeason = ProfileText(info, "Season", "", .03f, .865f, .97f, .92f, 20);
            var cupBar = AddImageBox(info, "CupStats", .03f, .79f, .97f, .86f, FromHex("FFF4CC"));
            if (EventSprite("RankTotalCups") != null) EventArt(cupBar, "RankTotalCups", .02f, .10f, .12f, .90f);
            if (EventSprite("RankHighestCups") != null) EventArt(cupBar, "RankHighestCups", .52f, .10f, .62f, .90f);
            rankCupsText = ProfileText(cupBar, "CupValues", "", .13f, .04f, .98f, .96f, 17);
            ProfileText(info, "Scoring", "Normal 2/1 • Hard 4/3/2 • Extreme 6/5/4/3 pts", .03f, .735f, .97f, .79f, 18);
            ProfileText(info, "Rewards", "Top 10 World Rewards", .03f, .685f, .97f, .735f, 21);
            for (int r = 1; r <= 10; r++)
            {
                float rowH = .048f;
                float topY = .680f - (r - 1) * .053f;
                var line = AddImageBox(info, "Reward " + r, .02f, topY - rowH, .98f, topY,
                    FromHex(r <= 3 ? "FFF4CC" : "F0F6FF"));
                ProfileText(line, "Position", "#" + r, .02f, 0, .17f, 1, 18);
                ProfileText(line, "Prize", FlowGame.LeaderboardRewardSummary(r), .18f, 0, .98f, 1, 15, TextAnchor.MiddleLeft);
            }
            void Details(bool show)
            {
                info.gameObject.SetActive(show);
                board.gameObject.SetActive(!show);
            }
            AddHomeControl(info, "Back to ranks", null, "Back", .23f, .01f, .77f, .125f, HomeTone.Lime, () => Details(false));
            var help = AddIconButton(frame, "Rank info", settingsIcon, 0, .875f, .146f, .997f,
                () => Details(!info.gameObject.activeSelf));
            var face = AddImage(help.transform, "Info face", Color.white, false);
            face.sprite = BuildPassInfoFace();
            face.preserveAspect = true;
            Place(face.rectTransform, .13f, .314f, .87f, .744f);
            showRankDetails = Details;

            // One-time LeaderboardTutorial overlay (mirrors RID 14010/14038).
            rankTutorialOverlay = AddImageBox(frame, "Leaderboard tutorial", .04f, .16f, .96f, .82f, new Color(.08f, .16f, .35f, .96f));
            var tutCard = AddImageBox(rankTutorialOverlay, "Card", .03f, .03f, .97f, .97f, FromHex("EEF6FF"));
            ProfileText(tutCard, "Heading", "Monthly Leaderboard!", .05f, .78f, .95f, .94f, 32);
            ProfileText(tutCard, "Body",
                "Clear levels from Level 30 to earn leaderboard points.\n\n" +
                "First-try wins and Hard/Extreme levels grant more points!\n" +
                "Finish in the Top 10 each month to claim coins & boosters.",
                .06f, .24f, .94f, .63f, 22);
            var medal=NewRect("Tutorial medal",tutCard);
            Place(medal,.27f,.605f,.73f,.79f);
            medal.gameObject.AddComponent<FlowSpinMesh>().Clip("Flow/Events/RankReward","top1_idle",640f);
            AddHomeControl(tutCard, "Got it", null, "Let's Go!", .22f, .05f, .78f, .20f, HomeTone.Lime, () =>
            {
                game.MarkLeaderboardTutorialSeen();
                rankTutorialOverlay.gameObject.SetActive(false);
            });
            rankTutorialOverlay.gameObject.SetActive(false);

            featurePanels.Add(overlay);
            overlay.gameObject.SetActive(false);
        }

        // One shared texture per finish. Keep the highlight and the lower bevel
        // inside the rounded silhouette so the viewport can clip rows cleanly.
        private static Sprite RankSurface(string light, string dark, int width = 448, int height = 64, int radius = 22)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[width * height];
            Color top = FromHex(light), bottom = FromHex(dark);
            for (int y = 0; y < height; y++)
            {
                var fill = Color.Lerp(bottom, top, y / (float)height);
                for (int x = 0; x < width; x++)
                {
                    float dx = Mathf.Max(0, radius - Mathf.Min(x, width - 1 - x));
                    float dy = Mathf.Max(0, radius - Mathf.Min(y, height - 1 - y));
                    float inset = radius + 1 - Mathf.Sqrt(dx * dx + dy * dy);
                    var color = fill;
                    if (inset < 4 && y < height / 2) color = Color.Lerp(fill, Color.black, .18f);
                    if (inset < 2 && y >= height / 2) color = Color.Lerp(fill, Color.white, .42f);
                    color.a = Mathf.Clamp01(inset);
                    pixels[y * width + x] = color;
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, width, height), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
        }

        void PreviewPodium(int rank)
        {
            if(rankProfile)UnityEngine.Object.Destroy(rankProfile.gameObject);
            rankProfile=NewRect("Podium preview",rankTitle.transform.parent);
            Stretch(rankProfile);
            var dim=AddImage(rankProfile,"Dim",new Color(0,0,0,.65f),false);
            Stretch(dim.rectTransform);
            dim.raycastTarget=true;
            var root=rankProfile;
            void Hide()=>root.gameObject.SetActive(false);
            dim.gameObject.AddComponent<Button>().onClick.AddListener(Hide);
            var panel=AddImageBox(root,"World prizes",.055f,.3f,.945f,.71f,FromHex("FFF0CF"));
            ProfileText(panel,"Rank","World #"+rank+" rewards",.03f,.74f,.97f,.94f,29);
            var prizes=FlowGame.LeaderboardPrizesForPlace(rank);
            for(int i=0;i<prizes.Length;i++)
            {
                float x=.5f+.19f*(i-(prizes.Length-1)*.5f);
                FoodPicture(panel,"Prize",FoodPrizeIcon(prizes[i].Type),x-.087f,.44f,x+.087f,.71f);
                ProfileText(panel,"Qty",prizes[i].Amount.ToString("N0"),x-.093f,.32f,x+.093f,.45f,21);
            }
            AddHomeControl(panel,"Back",null,"Back",.24f,.055f,.76f,.263f,HomeTone.Lime,Hide);
        }
        private Action<int> BuildRankCell(RectTransform parent)
        {
            var bg = AddImage(parent, "Rank card", Color.white, false);
            Stretch(bg.rectTransform);
            var shadow = bg.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(.03f, .1f, .27f, .56f);
            shadow.effectDistance = Vector2.down * 3;
            var medal = NewRect("Medal", parent);
            Place(medal, .025f, .07f, .122f, .97f);
            var medalArt = AddImage(medal, "MedalArt", Color.white, false);
            medalArt.preserveAspect = true;
            Stretch(medalArt.rectTransform);
            var ribbon = AddImageBox(medal, "Ribbon", .24f, .01f, .76f, .48f, Color.white).GetComponent<Image>();
            Image Coin(string name, float inset)
            {
                var layer = AddImage(medal, name, Color.white, false);
                layer.sprite = FlowSlimeView.CircleSprite;
                layer.preserveAspect = true;
                Place(layer.rectTransform, inset, .14f + inset, 1 - inset, 1 - inset);
                return layer;
            }
            var rim = Coin("Rim", 0);
            var ring = Coin("Ring", .045f);
            var center = Coin("Center", .125f);
            var place = ProfileText(parent, "Position", "", .005f, 0, .142f, 1, 30);
            var icon = NewRect("Avatar", parent);
            Place(icon, .14f, -.02f, .294f, 1.09f);
            var slime = new FlowSlimeView(icon, font, "Avatar", false, collectionPreview: true, drawShadow: true);
            var special = AddImage(icon, "Christmas avatar", Color.white, false);
            Stretch(special.rectTransform);
            special.preserveAspect = true;
            var player = ProfileText(parent, "Name", "", .307f, 0, .748f, 1, 28, TextAnchor.MiddleLeft);
            var caption = ProfileText(parent, "Score label", "Score", .755f, .50f, .977f, .98f, 21);
            var chip = AddImageBox(parent, "Score background", .764f, .16f, .965f, .56f, Color.white);
            var points = ProfileText(chip, "Score", "", 0, -.12f, 1, 1.12f, 24);
            points.color = Color.white;
            var outline = points.gameObject.AddComponent<Outline>();
            outline.effectDistance = new Vector2(1, -1);
            var touch=parent.gameObject.AddComponent<Button>();
            int podiumRank=0;
            var prizeButton=AddIconButton(parent,"Podium rewards",FoodPrizeIcon(1),.63f,.13f,.746f,.87f,
                ()=>PreviewPodium(podiumRank));
            touch.transition=Selectable.Transition.None;
            bg.raycastTarget=true;
            return index =>
            {
                var (name, score, self) = ranks[index];
                podiumRank=index+1;
                bool preview=index<3 && rankWorldTab;
                prizeButton.gameObject.SetActive(preview);
                Place(player.rectTransform,.307f,0,preview?.63f:.748f,1);
                int avatar=self?ProfileAvatar:0;
                string country="";
                if(!self && profilesReady && shownService is IMonthlyProfiles provider)
                {
                    if(!provider.TryProfile(shownRankOwner,profileSeason,rankScopes[(int)rankTab],
                        rankWorldTab?"":shownBucket,rankTab==LeaderboardTab.Master,index,name,score,out avatar,out country))
                        avatar=0;
                }
                bool known=avatar>=1 && (avatar<=FlowGame.SlimeSpeciesCount || avatar==25 || avatar==26);
                touch.onClick.RemoveAllListeners();
                touch.interactable=known;
                if(parent==pinnedRank)
                {
                    touch.interactable=true;
                    touch.onClick.AddListener(ScrollToCurrentPlayer);
                }
                else if(known)touch.onClick.AddListener(()=>ShowRankProfile(self?ProfileName:name,avatar,country,index,score));
                special.enabled=known && (avatar==25 || avatar==26);
                slime.Root.gameObject.SetActive(!special.enabled);
                if(special.enabled)special.sprite=SpecialAvatar(avatar);
                else slime.SetSpecies(known?avatar:game.QaSandboxActive?1+index%10:1,FromHex("86E9D1"),false);
                bg.sprite = rankSkins[self ? 4 : Mathf.Min(3, index)];
                Color ink = FromHex(index switch
                {
                    0 => "A24419",
                    1 => "3E5485",
                    2 => "843415",
                    _ => "514493"
                });
                medal.gameObject.SetActive(index < 3);
                if (index < 3)
                {
                    var mSprite = EventSprite("RankMedal" + (index + 1));
                    bool hasOrigMedal = mSprite != null;
                    medalArt.enabled = hasOrigMedal;
                    if (hasOrigMedal) medalArt.sprite = mSprite;
                    rim.enabled = ring.enabled = center.enabled = ribbon.enabled = !hasOrigMedal;
                    if (!hasOrigMedal)
                    {
                        rim.color = ink;
                        ring.color = FromHex(index == 0 ? "FFF791" : index == 1 ? "FFFFFF" : "FFDF92");
                        center.color = FromHex(index == 0 ? "FFC018" : index == 1 ? "B8CFF3" : "EE8A37");
                        ribbon.color = FromHex(index == 0 ? "FF4557" : index == 1 ? "37DBFE" : "54D58D");
                    }
                }
                place.rectTransform.anchoredPosition = index < 3 ? Vector2.up * 4 : Vector2.zero;
                place.fontSize = place.resizeTextMaxSize = index < 3 ? 24 : 30;
                place.text = index < 3 && medalArt.enabled ? "" : (index + 1).ToString();
                place.color = self && index >= 3 ? FromHex("194C10") : ink;
                player.text = self ? ProfileName : name;
                player.color = caption.color = self ? FromHex("174C10") : ink;
                var chipImg = chip.GetComponent<Image>();
                var scoreSprite = EventSprite(self ? "RankScoreMain" : index == 0 ? "RankScore1st" : "RankScoreOther");
                if (scoreSprite != null) { chipImg.sprite = scoreSprite; chipImg.color = Color.white; }
                else chipImg.color = self ? FromHex("469A00") : new Color(ink.r, ink.g, ink.b, .29f);
                outline.effectColor = self ? FromHex("336700") : ink;
                points.text = score.ToString("N0");
            };
        }

        private void OpenRank()
        {
            if (!game.RankUnlocked) return;
            rankScrollOffsets.Clear();
            historicalMonth=null;
            rankTab=LeaderboardTab.Monthly;
            OpenFeature(rankArea);
            openingRank=true;
            openingOwner=(FlowGame.LeaderboardBackend as IMonthlySettlementBackend)?.OwnerUid;
            showRankDetails(false);
            RefreshRankRows();
            if (rankTutorialOverlay != null)
                rankTutorialOverlay.gameObject.SetActive(!game.LeaderboardTutorialSeen);
        }

        string shownSeason;
        bool shownBreak;

        internal void TickRankSeason()
        {
            if(!rankArea || !rankArea.gameObject.activeInHierarchy)
            {
                openingRank=false;
                CancelQuickScroll();
                if(rankNotice && rankNotice.parent.gameObject.activeInHierarchy)RefreshRankNotice();
                return;
            }
            if(openingRank && !entrances.Exists(e=>e.Body==rankArea))
            {
                RefreshRankNotice(true);
                openingRank=false;
            }
            SampleQuickScroll(Time.unscaledTime-scrollStart);
            var service=FlowGame.LeaderboardBackend;
            if(shownSeason!=game.MonthlySeason || shownBreak!=game.MonthlyBreak || shownService!=service ||
               shownOnline!=(service?.IsOnline==true) || shownRankOwner!=(service as IMonthlySettlementBackend)?.OwnerUid ||
               shownBucket!=Bucket(service) || shownMaster!=(service is IMonthlyStandingsBackend a && a.MasterEnabled))
                RefreshRankRows();
            else if(shownBreak && historicalMonth==null && rankTab==LeaderboardTab.Monthly)UpdateRankTiming();
            while(standingsReplies.TryDequeue(out var apply))apply();
            if(historicalMonth==null && rankTab==LeaderboardTab.Monthly)UpdateRankTiming();
        }

        void UpdateRankTiming()
        {
            long remaining=Math.Max(0,((game.MonthlyBreak?game.MonthlyOpening:game.MonthlyEnd)-game.MonthlyNowMs+999)/1000);
            if(displayedSecond==remaining)return;
            displayedSecond=remaining;
            rankCountdown.text=(game.MonthlyBreak?"Opens in ":"Ends in ")+$"{remaining/86400}d {remaining/3600%24:00}:{remaining/60%60:00}:{remaining%60:00}";
            string label=game.MonthlySeason;
            if(MonthlySeasonTime.TryGetCalendarBounds(label,out var first,out _))
                label=DateTimeOffset.FromUnixTimeMilliseconds(first).ToString("MMMM yyyy",System.Globalization.CultureInfo.InvariantCulture);
            rankSeason.text=label;
            if(!game.MonthlyBreak)return;

            rankTitle.text="Season break";
            rankSummary.text="New season • Pending results";
        }

        private void RefreshRankRows()
        {
            if(FlowGame.LeaderboardBackend is not IMonthlyStandingsBackend { MasterEnabled:true })
                rankTab=LeaderboardTab.Monthly;
            if(rankProfile)rankProfile.gameObject.SetActive(false);
            profilesReady=false;
            displayedSecond=-1;
            shownSeason=game.MonthlySeason;
            shownBreak=game.MonthlyBreak;
            UpdateRankTiming();
            if (rankCupsText != null)
                rankCupsText.text = $"Total: {game.MonthlyTotalCups:N0}    •    Best: {game.MonthlyHighestCups:N0}";
            if (worldTabBtn != null && countryTabBtn != null)
            {
                var leftSprite = EventSprite(rankWorldTab ? "RankTabLeftOn" : "RankTabLeftOff");
                var rightSprite = EventSprite(!rankWorldTab ? "RankTabRightOn" : "RankTabRightOff");
                worldTabBtn.GetComponent<Image>().sprite = leftSprite ?? homeSkins[(int)(rankWorldTab ? HomeTone.Lime : HomeTone.White)];
                countryTabBtn.GetComponent<Image>().sprite = rightSprite ?? homeSkins[(int)(!rankWorldTab ? HomeTone.Lime : HomeTone.White)];
            }
            int request=++standingsRequest;
            var backend=shownService=FlowGame.LeaderboardBackend;
            var api=backend as IMonthlyStandingsBackend;
            var uid=shownRankOwner=(backend as IMonthlySettlementBackend)?.OwnerUid;
            var bucket=shownBucket=Bucket(backend);
            shownOnline=backend?.IsOnline==true;
            shownMaster=api?.MasterEnabled==true;
            bool tabs=shownMaster || historicalMonth!=null;
            bool master=rankTab==LeaderboardTab.Master;
            monthlyButton.gameObject.SetActive(tabs);
            masterButton.gameObject.SetActive(shownMaster);
            monthlyButton.GetComponent<Image>().sprite=homeSkins[(int)(master?HomeTone.White:HomeTone.Lime)];
            masterButton.GetComponent<Image>().sprite=homeSkins[(int)(master?HomeTone.Lime:HomeTone.White)];
            if (rankMasterBanner != null) rankMasterBanner.gameObject.SetActive(master);
            float y=tabs?.825f:.915f;
            Place((RectTransform)worldTabBtn.transform,.02f,y,.49f,y+.08f);
            Place((RectTransform)countryTabBtn.transform,.51f,y,.98f,y+.08f);
            Place(rankScroll.viewport,0,.102f,1,master ? y-.095f : y-.013f);
            bool past=master || historicalMonth!=null;
            string season=master?game.PreviousMonthlySeason:historicalMonth??shownSeason;
            bool world=rankWorldTab;
            profileSeason=season;
            if(past)rankCountdown.text=master?"Previous season":"Season history";
            rankTitle.text=master?"Top 10 "+season:past?season:"Leaderboard";
            BindRankRoster(null,false);
            if(shownBreak && !past){displayedSecond=-1;UpdateRankTiming();return;}
            if(game.QaSandboxActive)
            {
                if(past || !world)return;
                rankTitle.text="Leaderboard (Preview)";
                var demo=new List<(string,int,bool)>();
                for(int i=0;i<10;i++)demo.Add(("Slime Scout "+(i+1),FlowGame.OfflineRivalScore(season,i),false));
                demo.Add(("You",game.MonthlyScore,true));
                BindRankRoster(demo,true);
                return;
            }
            if(backend==null || string.IsNullOrEmpty(season) || (past && api==null) ||
                (api!=null && (string.IsNullOrWhiteSpace(uid) || (!world && string.IsNullOrWhiteSpace(bucket)))))return;
            string key=RankSnapshot.Key(uid,season,bucket,rankTab,world);
            bool persist=!string.IsNullOrWhiteSpace(uid) && (world || !string.IsNullOrWhiteSpace(bucket));
            string label=season+"  "+(world?"World":"Country "+bucket);
            bool received=false;
            long stamp=0;
            bool Valid()=>request==standingsRequest && backend==FlowGame.LeaderboardBackend &&
                uid==(backend as IMonthlySettlementBackend)?.OwnerUid && bucket==Bucket(backend) &&
                !game.QaSandboxActive && rankList && shownSeason==game.MonthlySeason;
            void Cached(string json)
            {
                if(received || !Valid() || string.IsNullOrEmpty(json))return;
                try
                {
                    var snap=JsonUtility.FromJson<RankSnapshot>(json);
                    if(snap==null || snap.key!=key || snap.rows==null || snap.saved<=stamp ||
                       (master && snap.rows.Length>10))return;
                    stamp=snap.saved;
                    BindRankRoster(new List<RankSnapshot.Entry>(snap.rows).ConvertAll(e=>(e.name,e.score,e.self)),false);
                    rankSummary.text=label+" (Cached)";
                }
                catch(ArgumentException){ }
            }
            var cloud=backend as IMonthlySnapshotCloud;
            if(persist)Cached(PlayerPrefs.GetString(key,""));
            if(!shownOnline)return;
            if(stamp==0)rankSummary.text="Loading standings...";
            if(persist && cloud!=null)
                try{cloud.ReadSnapshot(uid,key,json=>standingsReplies.Enqueue(()=>Cached(json)));}
                catch(Exception ex){Debug.LogWarning(ex.Message);}
            // Exact 0.68 LeaderboardSnapshotLoader.Tick (RID 13998): 900s freshness TTL & 5s minimum throttle.
            long nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            if (persist && !ShouldFetchRankSnapshot(key, stamp, nowMs, out _))
                return;
            if (persist) rankLastFetchMs[key] = nowMs;
            void Done(List<(string name,int score,bool self)> data)
            {
                int cap = master ? 10 : FlowGame.LeaderboardListLimit;
                var rows=data?.GetRange(0,Math.Min(cap,data.Count));
                standingsReplies.Enqueue(()=>{
                    if(!Valid() || received || !backend.IsOnline)return;
                    if(rows==null){if(stamp==0)rankSummary.text="Standings unavailable";return;}
                    received=true;
                    profilesReady=true;
                    firstBound=-1;
                    BindRankRoster(rows,false);
                    if(rows.Count>0 && past)rankSummary.text=label;
                    if(!persist)return;
                    long savedNow = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                    rankLastFetchMs[key] = savedNow;
                    var snapshot=new RankSnapshot{key=key,saved=savedNow,
                        rows=rows.ConvertAll(e=>new RankSnapshot.Entry{name=e.name,score=e.score,self=e.self}).ToArray()};
                    try
                    {
                        string json=JsonUtility.ToJson(snapshot);
                        PlayerPrefs.SetString(key,json);
                        PlayerPrefs.Save();
                        cloud?.SaveSnapshot(uid,key,json);
                    }
                    catch(Exception ex){Debug.LogWarning(ex.Message);}
                });
            }
            try
            {
                if(api!=null)api.RequestSnapshot(uid,season,world?MonthlyLeaderboardScope.World:MonthlyLeaderboardScope.Country,
                    world?"":bucket,master,Done);
                else backend.RequestStandings(season,world,game.MonthlyScore,Done);
            }
            catch(Exception){Done(null);}
        }

        private void BindRankRoster(List<(string name, int score, bool self)> roster,bool preview)
        {
            ranks.Clear();
            if (roster != null)
            {
                int cap = rankTab == LeaderboardTab.Master ? 10 : FlowGame.LeaderboardListLimit;
                int take = Math.Min(cap, roster.Count);
                for (int i = 0; i < take; i++) ranks.Add(roster[i]);
            }
            if(preview)
                ranks.Sort((a,b)=>b.score.CompareTo(a.score));

            int count = ranks.Count;
            CancelQuickScroll();
            rankScroll.StopMovement();
            Place(rankList, 0, 1 - count / (float)VisibleRows, 1, 1);
            // Mirrors LeaderboardVirtualList.SetRowsForScope (RID 14058): restore per-scope scroll offset.
            activeRankScopeKey = CurrentRankScopeKey;
            float savedY = count > 0 && rankScrollOffsets.TryGetValue(activeRankScopeKey, out float prevY)
                ? Mathf.Clamp(prevY, 0, MaxRankOffset)
                : 0f;
            rankList.anchoredPosition = new Vector2(0, savedY);
            firstBound=-1;
            foreach(Transform item in rankList)item.localScale=Vector3.one;
            while(rankCells.Count<Math.Min(count,VisibleRows+2))
                rankCells.Add(BuildRankCell(NewRect("Rank row",rankList)));
            playerIndex = ranks.FindIndex(r => r.self);
            if (playerIndex >= 0) currentPlayerRow(playerIndex);
            string mode = preview ? "Preview" : "Online";
            string scope = rankWorldTab ? "World" : "Country";
            rankSummary.text = count==0 ? "No standings available" : game.MonthlyBreak
                ? "The season has ended. Wait for new season."
                : $"Wins: {game.MonthlyWins}  •  {game.MonthlyScore} pts  •  {scope} ({mode})";
            UpdateRankFooter();
        }

        int firstBound=-1;
        private void UpdateRankFooter()
        {
            if (!string.IsNullOrEmpty(activeRankScopeKey) && rankList != null && ranks.Count > 0)
                rankScrollOffsets[activeRankScopeKey] = rankList.anchoredPosition.y;
            float height = rankScroll.viewport.rect.height;
            float first = height > 0 ? rankList.anchoredPosition.y * VisibleRows / height : 0;
            int start=Mathf.Clamp(Mathf.FloorToInt(first)-1,0,Math.Max(0,ranks.Count-rankCells.Count));
            if(start!=firstBound)
            {
                firstBound=start;
                for(int i=0;i<rankCells.Count;i++)
                {
                    int index=start+i;
                    var cell=(RectTransform)rankList.GetChild(i);
                    cell.gameObject.SetActive(index<ranks.Count);
                    if(index>=ranks.Count)continue;
                    Place(cell,0,1-(index+.95f)/ranks.Count,1,1-(index+.05f)/ranks.Count);
                    rankCells[i](index);
                }
            }
            bool overflow=ranks.Count>VisibleRows;
            rankUp.gameObject.SetActive(overflow && first>.01f);
            rankDown.gameObject.SetActive(overflow && first+VisibleRows<ranks.Count-.01f);
            float inset=overflow?.15f:0;
            Place(pinnedRank,inset,0,1-inset,.096f);
            Place(rankSummary.rectTransform,inset,0,1-inset,.105f);
            int row = playerIndex;
            bool visible = (row + .05f >= first && row + .95f <= first + VisibleRows);
            pinnedRank.gameObject.SetActive(row>=0 && !visible);
            rankSummary.gameObject.SetActive(row<0 || visible);
        }
    }
}
