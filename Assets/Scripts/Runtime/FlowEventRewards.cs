using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace FLow
{
    public sealed partial class FlowGame
    {
        // Exact 0.68 timed offer constants from ARM64 (RID 13442, 13465, 13580, 13581, 13476).
        internal const long OfferSixHoursSeconds = 21600L; // 6.0 hours (0xc21b88 = 21600.0)
        internal static readonly long ThanksgivingEndUtc =
            new DateTimeOffset(2026, 11, 30, 0, 0, 0, TimeSpan.Zero).ToUnixTimeSeconds();
        internal const string DefaultSpeedUpPackJson =
            "{\"versionPack\":1,\"levelShow\":80,\"startTime\":\"2026-11-18T00:00:00Z\",\"endTime\":\"2026-11-30T00:00:00Z\"}";

        // Exact 0.68 PlayerPrefs keys for SurveyOfferPopup (RID 14258, 14260).
        internal const string IsOpenSurveyKey = "IsOpenSurvey";
        internal const string SurveyRewardClaimedKey = "SVRewardClaimed";
        internal const string SurveyCountryOverrideKey = "FLow.Survey.Country";
        internal const string SurveyEnableOverrideKey = "FLow.Survey.EnableOverride";
        internal const string SurveyTargetCountry = "US"; // SurveyStep.ShouldRun (RID 13468, 0x44dc650)
        internal const float SurveyClaimDelaySeconds = 2.0f; // WaitForClaimReward (RID 14275)
        internal const int SurveyRewardGold = 1000; // 0xc22200

        [Serializable]
        internal sealed class SpeedUpPackConfig
        {
            public int versionPack;
            public int levelShow;
            public string startTime;
            public string endTime;
        }

        internal sealed class CommercialPackDef
        {
            public readonly string Name;
            public readonly string Sku;
            public readonly string Price;
            public readonly string FakePrice;
            public readonly string ArtKey;
            public readonly Prize[] Items;
            public CommercialPackDef(string name, string sku, string price, string fakePrice, string artKey, Prize[] items)
            {
                Name = name;
                Sku = sku;
                Price = price;
                FakePrice = fakePrice;
                ArtKey = artKey;
                Items = items;
            }
            public string Summary => Items != null && Items.Length > 0
                ? string.Join(" + ", Array.ConvertAll(Items, p => p.ToString()))
                : "";
        }

        // Exact 6 Coin Packs decoded from resources.assets (0x36181b4..0x361831c, 0x361bdb8..0x361c018).
        internal static readonly CommercialPackDef[] CoinPacks068 =
        {
            new CommercialPackDef("Coin Pack 1", "foodhunt.coin_1k2", "$1.99", null, "CoinPack1", new[] { new Prize(1, 1000) }),
            new CommercialPackDef("Coin Pack 2", "foodhunt.coin_2k", "$7.99", null, "CoinPack2", new[] { new Prize(1, 5000) }),
            new CommercialPackDef("Coin Pack 3", "foodhunt.coin_7k5", "$14.99", null, "CoinPack3", new[] { new Prize(1, 10000) }),
            new CommercialPackDef("Coin Pack 4", "foodhunt.coin_17k", "$19.99", null, "CoinPack4", new[] { new Prize(1, 15000) }),
            new CommercialPackDef("Coin Pack 5", "foodhunt.coin_25k", "$55.99", null, "CoinPack5", new[] { new Prize(1, 50000) }),
            new CommercialPackDef("Coin Pack 6", "foodhunt.coin_50k", "$99.99", null, "CoinPack6", new[] { new Prize(1, 100000) }),
        };

        // Exact 3 Shop Bundles decoded from resources.assets (0x361861c, 0x361869c, 0x3618b4c, 0x361c250..0x361c4ec).
        internal static readonly CommercialPackDef[] ShopBundles068 =
        {
            new CommercialPackDef("Mini Bundle", "foodhunt.mini_offer", "$14.99", "$18", "ShopMiniBundle",
                new[] { new Prize(1, 4000), new Prize(3, 30), new Prize(8, 2), new Prize(9, 2), new Prize(10, 2), new Prize(11, 2), new Prize(17, 10) }),
            new CommercialPackDef("Value Bundle", "foodhunt.value_offer", "$29.99", "$45", "ShopValueBundle",
                new[] { new Prize(1, 20000), new Prize(3, 360), new Prize(8, 6), new Prize(9, 6), new Prize(10, 6), new Prize(11, 6), new Prize(17, 30) }),
            new CommercialPackDef("Mega Bundle", "foodhunt.mega_offer", "$59.99", "$127", "ShopMegaBundle",
                new[] { new Prize(1, 40000), new Prize(3, 1440), new Prize(8, 16), new Prize(9, 16), new Prize(10, 16), new Prize(11, 16), new Prize(17, 60) }),
        };

        // Exact 5 Progressive Fail Offers (UserProfile.CurrFailOffer 0..4, resources.assets 0x3618364..0x361858c, 0x361c4f4..0x361c730).
        internal static readonly CommercialPackDef[] FailOffers068 =
        {
            new CommercialPackDef("Special Offer", "foodhunt.special_offer", "$4.99", null, "ShopFailOffer",
                new[] { new Prize(1, 2000), new Prize(8, 1), new Prize(9, 1), new Prize(10, 1), new Prize(11, 1), new Prize(3, 30), new Prize(17, 20) }),
            new CommercialPackDef("Premium Offer", "foodhunt.premium_offer", "$9.99", null, "ShopFailOffer1",
                new[] { new Prize(1, 4000), new Prize(8, 4), new Prize(9, 4), new Prize(10, 4), new Prize(11, 4), new Prize(3, 60), new Prize(17, 30) }),
            new CommercialPackDef("Ultimate Offer", "foodhunt.ultimate_offer", "$24.99", null, "ShopFailOffer2",
                new[] { new Prize(1, 15000), new Prize(8, 7), new Prize(9, 7), new Prize(10, 7), new Prize(11, 7), new Prize(3, 360), new Prize(17, 100) }),
            new CommercialPackDef("Master Offer", "foodhunt.master_offer", "$49.99", null, "ShopFailOffer3",
                new[] { new Prize(1, 35000), new Prize(8, 12), new Prize(9, 12), new Prize(10, 12), new Prize(11, 12), new Prize(3, 1440), new Prize(17, 200) }),
            new CommercialPackDef("Infinity Offer", "foodhunt.infinity_offer", "$99.99", null, "ShopFailOffer4",
                new[] { new Prize(1, 90000), new Prize(8, 20), new Prize(9, 20), new Prize(10, 20), new Prize(11, 20), new Prize(3, 1440), new Prize(17, 400) }),
        };

        // Exact 16 Survey Tally URLs decoded from SurveyOfferPopup..ctor (RID 14267).
        internal static readonly Dictionary<string, string> SurveyAndroidLinks = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["KR"] = "https://tally.so/r/Npx1VG",
            ["PT"] = "https://tally.so/r/EkG7XX",
            ["RU"] = "https://tally.so/r/PdNZeb",
            ["JP"] = "https://tally.so/r/rjQ885",
            ["DE"] = "https://tally.so/r/RGQqAv",
            ["FR"] = "https://tally.so/r/jarADQ",
            ["ES"] = "https://tally.so/r/PdNJpB",
            ["_"]  = "https://tally.so/r/zxA8Ea",
        };

        internal static readonly Dictionary<string, string> SurveyIosLinks = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["KR"] = "https://tally.so/r/44YgdO",
            ["PT"] = "https://tally.so/r/jarO2E",
            ["RU"] = "https://tally.so/r/ZjApyy",
            ["JP"] = "https://tally.so/r/QKq6yp",
            ["DE"] = "https://tally.so/r/9qYz5Y",
            ["FR"] = "https://tally.so/r/WO6vda",
            ["ES"] = "https://tally.so/r/rjQxWv",
            ["_"]  = "https://tally.so/r/xX7eBo",
        };

        internal static string GetSurveyLinkByCountry(string countryCode, bool ios = false)
        {
            var dict = ios ? SurveyIosLinks : SurveyAndroidLinks;
            if (!string.IsNullOrEmpty(countryCode) && dict.TryGetValue(countryCode, out var url)) return url;
            return dict["_"];
        }

        internal static string OfferPriceLabel(int index, int choice = 0) => index switch
        {
            0 => "$1.99",
            1 => choice == 1 ? "$7.99" : "$9.99",
            2 => choice == 1 ? "$19.99" : "$7.99",
            3 => choice switch { 1 => "$9.99", 2 => "$14.99", _ => "$19.99" },
            4 => "FREE",
            5 => "$11.99",
            6 => choice switch { 1 => "$2.99", 2 => "$4.99", 3 => "$7.99", _ => "$2.99–$7.99" },
            _ => ""
        };

        // Exact FakePrice strikethrough anchors from IAPData (StarterPackFake=$9.4, NoAdsPackFake=$22).
        internal static string OfferFakePriceLabel(int index, int choice = 0) => index switch
        {
            0 => "$9.4",
            1 => choice == 0 ? "$22" : null,
            _ => null
        };

        internal static int RankSeed(string month)
        {
            int seed=0;
            foreach (char c in month??"") seed=(seed*31+c)%997;
            return seed%31;
        }

        bool IsRankPreview(LiveProgress.Season row) =>
            TestMode && QaSandboxActive && row.preview && row.month=="QA-Top1";

        static string MonthlyOwner()
        {
            try { return (LeaderboardBackend as IMonthlySettlementBackend)?.OwnerUid; }
            catch(Exception) { return null; }
        }

        bool TryWorldResult(LiveProgress.Season row,out MonthlyWorldResult result)
        {
            result=null;
            if(row.preview || QaSandboxActive || !(LeaderboardBackend is IMonthlySettlementBackend service))return false;
            try
            {
                string uid=service.OwnerUid;
                if(string.IsNullOrWhiteSpace(uid) || !service.IsOnline ||
                   (!string.IsNullOrEmpty(row.ownerUid) && row.ownerUid!=uid) ||
                   !service.TryGetWorldResult(row.month,out var r) || r==null ||
                   service!=LeaderboardBackend || service.OwnerUid!=uid ||
                   r.ownerUid!=uid || r.seasonId!=row.month || !r.processed || !r.finalized ||
                   r.rank<0 || r.score<0 || r.isTop10!=(r.rank>=1 && r.rank<=10))return false;
                result=r;
                return true;
            }
            catch(Exception ex)
            {
                if(row.rewardState!=LeaderboardRewardStatus.Requested &&
                   row.rewardState!=LeaderboardRewardStatus.Error && !row.collected && !HasRankJournal(row))
                    RankReadFailed(row,"Could not load the season result");
                Debug.LogWarning("Leaderboard result unavailable: "+ex.GetType().Name);
                return false;
            }
        }

        // RID 13846 distinguishes final rank from permission to pay.
        internal bool CanClaimSeason(LiveProgress.Season row)
        {
            if(row==null || row.collected || row==requestingRank || HasRankJournal(row))return false;
            if(IsRankPreview(row))return row.place==1;
            return row.finalized && TryWorldResult(row,out var r) &&
                row.ownerUid==r.ownerUid && row.place==r.rank && row.score==r.score &&
                r.isTop10 && !r.alreadyRequested && r.rewardRequested && r.grantAuthorized &&
                !string.IsNullOrWhiteSpace(r.rewardRequestId) && row.rewardRequestId==r.rewardRequestId &&
                !Live.seasons.Exists(other=>other.collected &&
                    (other.month==row.month || other.rewardRequestId==r.rewardRequestId));
        }

        internal bool HasPendingSeasonReward => Live?.seasons!=null && (PendingRankPresentation!=null || Live.seasons.Exists(CanClaimSeason));

        void ArchiveRank(string month,int score)
        {
            if(string.IsNullOrEmpty(month) || Live.seasons.Exists(s=>s.month==month))return;
            Live.previousMonth=month;
            Live.previousPlace=0;
            Live.previousScore=score;
            Live.seasons.Insert(0,new LiveProgress.Season{month=month,score=score,
                ownerUid=MonthlyOwner()});
        }

        internal void RefreshSeasonResults()
        {
            if(Live==null)return;
            Live.seasons ??= new System.Collections.Generic.List<LiveProgress.Season>();
            int total=0;
            bool changed=false;
            foreach(var row in Live.seasons)
            {
                if(row.collected || HasRankJournal(row) || row==requestingRank)continue;
                if(!IsRankPreview(row))
                {
                    if(TryWorldResult(row,out var r))
                    {
                        changed |= AcceptRankResult(row,r);
                        changed |= !row.finalized || row.place!=r.rank || row.score!=r.score ||
                            row.rewardRequestId!=r.rewardRequestId || row.ownerUid!=r.ownerUid;
                        row.finalized=true;
                        row.ownerUid=r.ownerUid;
                        row.place=r.rank;
                        row.score=r.score;
                        row.rewardRequestId=r.rewardRequestId;
                    }
                    else if(!row.finalized)
                    {
                        if(row.rewardState==LeaderboardRewardStatus.Loading)
                        {
                            row.rewardState=LeaderboardRewardStatus.PendingResult;
                            changed=true;
                        }
                        // Legacy saves used simulated rivals; retain score only.
                        changed |= row.place!=0;
                        row.place=0;
                    }
                }
                int prize=CanClaimSeason(row)?LeaderboardGoldForPlace(row.place):0;
                changed |= row.prize!=prize;
                row.prize=prize;
                total+=prize;
                if(row.month==Live.previousMonth)
                {
                    changed |= Live.previousPlace!=row.place || Live.previousScore!=row.score;
                    Live.previousPlace=row.place;
                    Live.previousScore=row.score;
                }
            }
            changed |= Live.monthlyPrize!=total;
            Live.monthlyPrize=total;
            if(changed)SaveEvents();
        }

        Prize[] CardOfferItems(int key)
        {
            var offer=Array.Find(packCatalog.offers,o=>o.key==key);
            return Array.ConvertAll(offer.prizes,p=>new Prize(p.type,p.amount));
        }

        internal string CardOfferLabel(int key) =>
            string.Join(" + ",Array.ConvertAll(CardOfferItems(key),p=>p.ToString()));

        internal bool IsRemoveAds => Live != null && (Live.offers & 2) != 0;

        // Exact 0.68 HomeStartManager.CheckResetNewDay (RID 13579).
        internal bool CheckOfferResetNewDay(long now)
        {
            if (Live == null) return false;
            var dt = DateTimeOffset.FromUnixTimeSeconds(now).UtcDateTime;
            int dayKey = dt.Year * 10000 + dt.Month * 100 + dt.Day;
            if (Live.lastOfferDay == 0)
            {
                Live.lastOfferDay = dayKey;
                return true;
            }
            if (dayKey <= Live.lastOfferDay) return false;
            Live.lastOfferDay = dayKey;
            Live.isInterShown = false;
            Live.isNoAdsCoinShown = false;
            Live.openHomeCount = 1;
            Live.noAdsCdEnd = now;
            Live.starterCdEnd = now;
            Live.shownOfferSteps &= ~(1 | 2);
            return true;
        }

        // Exact 0.68 StarterOfferStep.PrepareForEntry (RID 13460) & ShouldRun (RID 13461) & Run (RID 13465).
        internal void PrepareStarterOfferForEntry()
        {
            if (Live == null) return;
            if (highestLevel >= 11 && !Live.isStarterClaimed && !Live.isStarterPackShown)
            {
                Live.isStarterPackShown = true;
                Live.openHomeCount++;
                SaveEvents();
            }
        }

        internal bool CanShowStarterOfferStep =>
            Live != null && highestLevel >= 11 && !Live.isStarterClaimed && (Live.offers & 1) == 0 && Live.openHomeCount == 2;

        internal void ActivateStarterOffer(long now)
        {
            if (Live == null) return;
            Live.isStarterPackShown = true;
            Live.starterCdEnd = now + OfferSixHoursSeconds;
            Live.shownOfferSteps |= 1;
            SaveEvents();
        }

        // Exact 0.68 HomeStartManager.IsStarterExpired (RID 13581) with 21,600s clock-tamper clamp.
        internal bool IsStarterExpired(long now)
        {
            if (Live == null) return true;
            if (Live.starterCdEnd > now && Live.starterCdEnd - now > OfferSixHoursSeconds)
            {
                Live.starterCdEnd = now;
                SaveEvents();
            }
            if (now >= Live.starterCdEnd || Live.isStarterClaimed || (Live.offers & 1) != 0) return true;
            return Live.openHomeCount < 2;
        }

        // Exact 0.68 NoAdsOfferStep.ShouldRun (RID 13441) & Run (RID 13442) & IsNoAdsExpired (RID 13580).
        internal void MarkInterstitialShown()
        {
            if (Live == null || Live.isInterShown) return;
            Live.isInterShown = true;
            SaveEvents();
        }

        internal bool CanShowNoAdsOfferStep =>
            Live != null && !Live.isNoAdsCoinShown && Live.isInterShown && !IsRemoveAds;

        internal void ActivateNoAdsOffer(long now)
        {
            if (Live == null) return;
            Live.isNoAdsCoinShown = true;
            Live.noAdsCdEnd = now + OfferSixHoursSeconds;
            Live.shownOfferSteps |= 2;
            SaveEvents();
        }

        internal bool IsNoAdsExpired(long now)
        {
            if (Live == null) return true;
            if (Live.noAdsCdEnd > now && Live.noAdsCdEnd - now > OfferSixHoursSeconds)
            {
                Live.noAdsCdEnd = now;
                SaveEvents();
            }
            return now >= Live.noAdsCdEnd || IsRemoveAds;
        }

        // Exact 0.68 ThanksgivingOfferStep.IsActive (RID 13473), IsThanksGivingExpired (RID 13582), CheckUnlockedContent (RID 14283).
        internal bool IsThanksGivingAllClaimed => Live != null && (Live.thanksgivingMask & 4) != 0;
        internal bool ThanksGivingAllAvailable => Live != null && (Live.thanksgivingMask & 3) == 0 && !IsThanksGivingAllClaimed;

        internal bool IsThanksGivingActive(long now)
        {
            if (Live == null || IsThanksGivingAllClaimed) return false;
            if (TestMode && Rules != null && Rules.showPreviewEvents && now >= ThanksgivingEndUtc) return true;
            if (now >= ThanksgivingEndUtc) return false;
            return Live.thanksGivingCdStart == 0 || now > Live.thanksGivingCdStart;
        }

        internal bool IsThanksGivingExpired(long now)
        {
            if (Live == null || IsThanksGivingAllClaimed) return true;
            if (TestMode && Rules != null && Rules.showPreviewEvents && now >= ThanksgivingEndUtc) return false;
            if (Live.thanksGivingCdStart > 0 && now < Live.thanksGivingCdStart) return true;
            return now > ThanksgivingEndUtc;
        }

        // Exact 0.68 SpeedUpPackActivation (RID 14201-14213): parses RemoteConfig "speedUpPack" JSON & versionPack reset.
        internal SpeedUpPackConfig ActiveSpeedUpConfig { get; private set; }
        internal long SpeedUpStartUtc { get; private set; }
        internal long SpeedUpEndUtc { get; private set; }

        internal static bool TryParseSpeedUpConfig(string raw, out SpeedUpPackConfig cfg, out long startUtc, out long endUtc)
        {
            cfg = null; startUtc = endUtc = 0;
            if (string.IsNullOrWhiteSpace(raw)) return false;
            try
            {
                cfg = JsonUtility.FromJson<SpeedUpPackConfig>(raw);
                if (cfg == null || cfg.versionPack < 1 || cfg.levelShow < 1) return false;
                if (!DateTimeOffset.TryParse(cfg.startTime, System.Globalization.CultureInfo.InvariantCulture,
                        System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal, out var s))
                    return false;
                if (!DateTimeOffset.TryParse(cfg.endTime, System.Globalization.CultureInfo.InvariantCulture,
                        System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal, out var e))
                    return false;
                if (e <= s) return false;
                startUtc = s.ToUnixTimeSeconds();
                endUtc = e.ToUnixTimeSeconds();
                return true;
            }
            catch (ArgumentException) { return false; }
        }

        internal bool UpdateSpeedUpPackActivation(long now)
        {
            if (Live == null) return false;
            string raw = DefaultSpeedUpPackJson;
            try
            {
                if (RemoteConfig != null && RemoteConfig.TryGetString("speedUpPack", out var remoteRaw) &&
                    !string.IsNullOrWhiteSpace(remoteRaw))
                    raw = remoteRaw;
            }
            catch (Exception) { /* fallback to packaged 0.68 default */ }
            if (!TryParseSpeedUpConfig(raw, out var cfg, out long s, out long e)) return false;
            ActiveSpeedUpConfig = cfg;
            SpeedUpStartUtc = s;
            SpeedUpEndUtc = e;
            if (cfg.versionPack > Live.speedUpPackVersion)
            {
                bool bumpFromPrior = Live.speedUpPackVersion > 0;
                Live.speedUpPackVersion = cfg.versionPack;
                Live.speedUpCdStart = s;
                if (bumpFromPrior)
                {
                    Live.isSpeedUpPackShown = false;
                    Live.isSpeedUpPackClaimed = false;
                    Live.offers &= ~4;
                    Live.shownOfferSteps &= ~4;
                }
                return true;
            }
            return false;
        }

        internal bool IsSpeedUpPackActive(long now)
        {
            if (Live == null) return false;
            if (ActiveSpeedUpConfig == null) UpdateSpeedUpPackActivation(now);
            var cfg = ActiveSpeedUpConfig;
            if (cfg == null || Live.isSpeedUpPackClaimed || (Live.offers & 4) != 0) return false;
            if (highestLevel < cfg.levelShow || Live.speedUpPackVersion != cfg.versionPack) return false;
            if (TestMode && Rules != null && Rules.showPreviewEvents) return true;
            return now >= SpeedUpStartUtc && now < SpeedUpEndUtc;
        }

        // Exact 0.68 SurveyStep (RID 13468-13469) & SurveyOfferPopup (RID 14258-14275).
        internal static bool IsOpenSurvey
        {
            get => PlayerPrefs.GetInt(IsOpenSurveyKey, 0) == 1;
            set { PlayerPrefs.SetInt(IsOpenSurveyKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        internal static bool SurveyRewardClaimed
        {
            get => PlayerPrefs.GetInt(SurveyRewardClaimedKey, 0) == 1;
            set { PlayerPrefs.SetInt(SurveyRewardClaimedKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        internal bool IsSurveyEnabledRemote
        {
            get
            {
                if (TestMode && PlayerPrefs.GetInt(SurveyEnableOverrideKey, 0) == 1) return true;
                try
                {
                    if (RemoteConfig != null && RemoteConfig.TryGetString("EnableSurvey", out var val))
                        return string.Equals(val?.Trim(), "true", StringComparison.OrdinalIgnoreCase);
                }
                catch (Exception) { }
                return false; // Packaged resources.assets @0x361d150 default = "false"
            }
        }

        internal string SurveyCountryCode
        {
            get
            {
                string ov = PlayerPrefs.GetString(SurveyCountryOverrideKey, "");
                if (!string.IsNullOrEmpty(ov)) return ov;
                return SurveyTargetCountry;
            }
        }

        internal bool CanRunSurveyStep =>
            IsSurveyEnabledRemote && !IsOpenSurvey && highestLevel >= 50 &&
            string.Equals(SurveyCountryCode, SurveyTargetCountry, StringComparison.Ordinal);

        internal bool HasUnclaimedSurveyReward => IsOpenSurvey && !SurveyRewardClaimed;

        // Mirrors SurveyOfferPopup.Start (RID 14262): crash recovery if app closed during the 2.0s wait.
        internal bool TryRecoverPendingSurveyReward()
        {
            if (!HasUnclaimedSurveyReward) return false;
            SurveyRewardClaimed = true;
            GrantPrizes(OfferPackItems(4, 0), savePacks: false);
            if (Live != null)
            {
                Live.offers |= 16;
                Live.receipt = "Survey reward recovered (+1,000 gold)";
                SaveEvents();
            }
            return true;
        }

        // Mirrors SurveyOfferPopup.OpenSurveyButtonClicked (RID 14265) + WaitForClaimReward (RID 14275).
        internal string OpenSurveyAndClaim(Action onRewardGranted = null, bool openBrowser = true)
        {
            bool isIos = Application.platform == RuntimePlatform.IPhonePlayer;
            string url = GetSurveyLinkByCountry(SurveyCountryCode, isIos);
            IsOpenSurvey = true;
            if (Live != null)
            {
                Live.shownOfferSteps |= 16;
                SaveEvents();
            }
            if (openBrowser && !Application.isBatchMode)
            {
                try { Application.OpenURL(url); }
                catch (Exception) { }
            }
            if (!SurveyRewardClaimed)
                StartCoroutine(WaitForSurveyClaimCoroutine(onRewardGranted));
            return url;
        }

        private IEnumerator WaitForSurveyClaimCoroutine(Action onRewardGranted)
        {
            yield return new WaitForSecondsRealtime(SurveyClaimDelaySeconds);
            if (!SurveyRewardClaimed)
            {
                SurveyRewardClaimed = true;
                GrantPrizes(OfferPackItems(4, 0), savePacks: false);
                if (Live != null)
                {
                    Live.offers |= 16;
                    Live.receipt = "Survey reward (+1,000 gold)";
                    SaveEvents();
                }
                onRewardGranted?.Invoke();
            }
        }

        // Exact 0.68 HomeMainPopup.CheckShowButton (RID 14142): returns active home offer index & deadline for Home HUD badge.
        internal bool IsHomeStarterButtonVisible(long now) =>
            Live != null && Live.isStarterPackShown && !IsStarterExpired(now);
        internal bool IsHomeNoAdsButtonVisible(long now) =>
            Live != null && Live.isNoAdsCoinShown && !IsNoAdsExpired(now);
        internal bool IsHomeThanksGivingButtonVisible(long now) =>
            Live != null && Live.isThanksGivingShown && !IsThanksGivingExpired(now);
        internal bool IsHomeSpeedUpButtonVisible(long now) =>
            IsSpeedUpPackActive(now);

        // Mirrors GameOutOfTime.CheckActiveFailOffer (RID 10654): FailOffer -> StarterPack -> NoAds -> BattlePass.
        internal bool HasReviveStarterOffer(long now) => IsHomeStarterButtonVisible(now);
        internal bool HasReviveNoAdsOffer(long now) => IsHomeNoAdsButtonVisible(now);
        internal bool HasReviveBattlePassOffer =>
            PassUnlocked && season != null && !season.premium && season.end > UtcSeconds;

        internal bool ActivatePremiumPassPreview()
        {
            if (!TestMode || !HasReviveBattlePassOffer) return false;
            season.premium = true;
            SavePass();
            RecordIapPurchaseProfile(StoreProductId(100));
            PlayerPrefs.Save();
            return true;
        }

        // Exact 0.68 ShopGameplay.CheckShowOffers (RID 10767) & GameOutOfTime.CheckActiveFailOffer (RID 10654).
        internal bool HasActiveFailOffer => Live != null && highestLevel >= 5 && Live.currFailOffer >= 0 && Live.currFailOffer < FailOffers068.Length;
        internal CommercialPackDef CurrentFailOffer => HasActiveFailOffer ? FailOffers068[Live.currFailOffer] : null;
        internal bool ShouldShowShopStarterOffer(long now) =>
            Live != null && highestLevel >= 5 && Live.isStarterPackShown && !IsStarterExpired(now);

        internal bool PreviewCoinPack(int tierIndex)
        {
            if (!TestMode || tierIndex < 0 || tierIndex >= CoinPacks068.Length) return false;
            var pack = CoinPacks068[tierIndex];
            GrantPrizes(pack.Items, savePacks: false);
            RecordIapPurchaseProfile(pack.Sku);
            Live.receipt = pack.Name + " preview • No charge";
            SaveEvents();
            return true;
        }

        internal bool PreviewShopBundle(int bundleIndex)
        {
            if (!TestMode || bundleIndex < 0 || bundleIndex >= ShopBundles068.Length) return false;
            var pack = ShopBundles068[bundleIndex];
            GrantPrizes(pack.Items, savePacks: false);
            RecordIapPurchaseProfile(pack.Sku);
            Live.receipt = pack.Name + " preview • No charge";
            SaveEvents();
            return true;
        }

        // Mirrors IAPFailPack.HandleBuySuccess (RID 7125) & IAPOfferPack.HandleBuySuccess (RID 7152):
        // grants active FailOffer tier and increments UserProfile.CurrFailOffer++.
        internal bool PreviewFailOffer()
        {
            if (!TestMode || !HasActiveFailOffer) return false;
            var pack = FailOffers068[Live.currFailOffer];
            GrantPrizes(pack.Items, savePacks: false);
            RecordIapPurchaseProfile(pack.Sku);
            Live.currFailOffer++;
            Live.receipt = pack.Name + " preview • Next tier unlocked";
            SaveEvents();
            return true;
        }

        // Exact 0.68 unlock levels from resources.assets & ARM64 (RIDs 13461, 13472, 13468, SpeedUpPack1).
        internal int OfferUnlockLevel(int index) => index switch
        {
            0 => 11, // StarterPack (RID 13461 cmp w0, #0xb)
            1 => 11, // NoAdsPack / NoAds (after first interstitial)
            2 => ActiveSpeedUpConfig?.levelShow ?? 80, // SpeedUpPack1/2 (resources.assets levelShow = 80)
            3 => 26, // ThanksGiving1/2/All (RID 13472 cmp w0, #0x1a)
            4 => 50, // SurveyOfferPopup (RID 13468 cmp w0, #0x32)
            5 or 6 => Schedule.cardCollectionLiveOps.levelShow,
            _ => 1
        };

        // Exact 0.68 offer reward tables decoded from resources.assets (0x3618720..0x3618b20) & libil2cpp.so (0xc22200).
        internal static Prize[] OfferPackItems(int index, int choice = 0) => index switch
        {
            // StarterPack ($1.99, Fake $9.4): 2000 Gold + 30m Infinite Hearts + 30m Speed 2x
            0 => new[] { new Prize(1, 2000), new Prize(3, 30), new Prize(17, 30) },
            // NoAdsPack ($9.99, Fake $22) vs NoAds ($7.99)
            1 => choice == 1
                ? Array.Empty<Prize>()
                : new[] { new Prize(1, 2000), new Prize(3, 30), new Prize(8, 2), new Prize(9, 2), new Prize(10, 2), new Prize(11, 2), new Prize(17, 30) },
            // SpeedUpPack1 ($7.99: 7d UnlimitedSpeedUp) vs SpeedUpPack2 ($19.99: 30d UnlimitedSpeedUp + 2000 Gold + 2x all boosters)
            2 => choice == 1
                ? new[] { new Prize(19, 30), new Prize(1, 2000), new Prize(8, 2), new Prize(9, 2), new Prize(10, 2), new Prize(11, 2) }
                : new[] { new Prize(19, 7) },
            // ThanksGiving1 ($9.99), ThanksGiving2 ($14.99), ThanksGivingAll ($19.99)
            3 => choice switch
            {
                1 => new[] { new Prize(15, 25), new Prize(1, 2000), new Prize(3, 1440), new Prize(17, 60) },
                2 => new[] { new Prize(16, 10), new Prize(8, 5), new Prize(9, 5), new Prize(10, 5), new Prize(11, 5) },
                _ => new[] { new Prize(15, 25), new Prize(16, 10), new Prize(1, 2000), new Prize(3, 1440), new Prize(17, 60), new Prize(8, 5), new Prize(9, 5), new Prize(10, 5), new Prize(11, 5) }
            },
            // SurveyOfferPopup (RID 14275, 0xc22200): 1,000 Gold
            4 => new[] { new Prize(1, SurveyRewardGold) },
            _ => Array.Empty<Prize>()
        };

        internal static string OfferPackLabel(int index, int choice = 0)
        {
            var items = OfferPackItems(index, choice);
            string joined = items.Length > 0 ? string.Join(" + ", Array.ConvertAll(items, p => p.ToString())) : "";
            if (index == 1) return string.IsNullOrEmpty(joined) ? "Remove Ads" : "Remove Ads + " + joined;
            return joined;
        }

        // Exact per-offer independent deadlines matching OfferDS (RID 6821, 13442, 13465, 13476, 14212).
        internal long OfferDeadline(int index) => index switch
        {
            0 => Live.starterCdEnd > 0 ? Live.starterCdEnd : Live.offersEnd,
            1 => Live.noAdsCdEnd > 0 ? Live.noAdsCdEnd : Live.offersEnd,
            2 => SpeedUpEndUtc > EventNow ? SpeedUpEndUtc : Live.offersEnd,
            3 => ThanksgivingEndUtc > EventNow ? ThanksgivingEndUtc : Live.offersEnd,
            5 => Live.kitEnd,
            6 => Live.pickEnd,
            _ => Live.offersEnd
        };

        internal bool PreviewOffer(int index,int choice=0)
        {
            if (!TestMode || index<0 || index>6 || EventNow>=OfferDeadline(index) ||
                (index>=5 && !CanCollect)) return false;
            int bit=1<<index;
            if(index==5 && choice!=0)
            {
                if(choice<1 || choice>2 || (Live.offers&32)==0)return false;
                bit=1<<(6+choice);
            }
            if(index==3)
            {
                // OfferDS.MarkThanksGivingPurchased (RID 6860) & ThanksGivingPopup.CheckUnlockedContent (RID 14283):
                // Buying Pack 1 or Pack 2 immediately hides All Pack (!Claimed1 && !Claimed2).
                int tgBit = choice == 1 ? 1 : choice == 2 ? 2 : 7;
                if ((Live.thanksgivingMask & 4) != 0) return false;
                if (choice == 1 && (Live.thanksgivingMask & 1) != 0) return false;
                if (choice == 2 && (Live.thanksgivingMask & 2) != 0) return false;
                if ((choice == 0 || choice == 3) && (Live.thanksgivingMask & 3) != 0) return false;
                GrantPrizes(OfferPackItems(3, choice), savePacks: false);
                RecordIapPurchaseProfile(StoreProductId(3, choice));
                Live.thanksgivingMask |= tgBit;
                if ((Live.thanksgivingMask & 3) == 3) Live.thanksgivingMask |= 4;
                if ((Live.thanksgivingMask & 4) != 0) Live.offers |= bit;
                Live.receipt = "Preview saved • No charge";
                SaveEvents();
                return true;
            }
            if((Live.offers&bit)!=0)return false;
            switch(index)
            {
                case 0:
                    GrantPrizes(OfferPackItems(0, 0), savePacks: false);
                    RecordIapPurchaseProfile(StoreProductId(0, 0));
                    Live.isStarterClaimed = true;
                    break;
                case 1:
                    if (choice < 0 || choice > 1) return false;
                    GrantPrizes(OfferPackItems(1, choice), savePacks: false);
                    RecordIapPurchaseProfile(StoreProductId(1, choice));
                    break;
                case 2:
                    if (choice < 0 || choice > 1) return false;
                    GrantPrizes(OfferPackItems(2, choice), savePacks: false);
                    RecordIapPurchaseProfile(StoreProductId(2, choice));
                    Live.isSpeedUpPackClaimed = true;
                    break;
                case 4:
                    if(choice<1 || choice>3)return false;
                    Live.surveyAnswer=choice;
                    IsOpenSurvey = true;
                    SurveyRewardClaimed = true;
                    GrantPrizes(OfferPackItems(4, choice), savePacks: false);
                    break;
                case 5:
                    GrantPrizes(CardOfferItems(choice==0?30:choice),savePacks:false);
                    if (choice == 0) RecordIapPurchaseProfile(StoreProductId(5, 0));
                    break;
                case 6:
                    if(choice<1 || choice>3)return false;
                    GrantPrizes(CardOfferItems(30+choice),savePacks:false);
                    RecordIapPurchaseProfile(StoreProductId(6, choice));
                    break;
            }
            if(index==6)Live.offerChoice=choice;
            Live.offers|=bit;
            Live.receipt="Preview saved • No charge";
            SaveEvents();
            return true;
        }

    }
}
