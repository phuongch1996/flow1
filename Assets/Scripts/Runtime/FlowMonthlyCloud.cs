using System;
using System.Collections.Generic;
using UnityEngine;

namespace FLow
{
    // Exact 0.68 MonthlyLeaderboardCountryConfig (RID 2135-2139) decoded from libil2cpp.so + .rela.dyn.
    public static class MonthlyLeaderboardCountryConfig
    {
        public const string FallbackBucket = "OTHER";

        // 23 supported country buckets in exact 0.68 order.
        public static readonly string[] SupportedCountryCodes =
        {
            "US", "RU", "JP", "DE", "GB", "IN", "FR", "TR", "KR", "CA",
            "ES", "ID", "IT", "BR", "PL", "MX", "AU", "TH", "NL", "VN",
            "PH", "MY", "CN"
        };

        private static readonly HashSet<string> SupportedSet =
            new HashSet<string>(SupportedCountryCodes, StringComparer.Ordinal);

        // 24 exact 3-letter ISO & UK->GB aliases from MonthlyLeaderboardCountryConfig..cctor (RID 2139).
        private static readonly Dictionary<string, string> Aliases =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["UK"]  = "GB",
                ["USA"] = "US",
                ["RUS"] = "RU",
                ["JPN"] = "JP",
                ["DEU"] = "DE",
                ["GBR"] = "GB",
                ["IND"] = "IN",
                ["FRA"] = "FR",
                ["TUR"] = "TR",
                ["KOR"] = "KR",
                ["CAN"] = "CA",
                ["ESP"] = "ES",
                ["IDN"] = "ID",
                ["ITA"] = "IT",
                ["BRA"] = "BR",
                ["POL"] = "PL",
                ["MEX"] = "MX",
                ["AUS"] = "AU",
                ["THA"] = "TH",
                ["NLD"] = "NL",
                ["VNM"] = "VN",
                ["PHL"] = "PH",
                ["MYS"] = "MY",
                ["CHN"] = "CN"
            };

        public static string NormalizeCountryCode(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "";
            string code = raw.Trim().ToUpperInvariant();
            if (Aliases.TryGetValue(code, out var mapped)) code = mapped;
            if (code.Length != 2) return "";
            return code[0] >= 'A' && code[0] <= 'Z' && code[1] >= 'A' && code[1] <= 'Z' ? code : "";
        }

        public static bool IsSupportedCountry(string raw)
        {
            string code = NormalizeCountryCode(raw);
            return code.Length == 2 && SupportedSet.Contains(code);
        }

        public static string GetCountryBucket(string raw)
        {
            string code = NormalizeCountryCode(raw);
            return code.Length == 2 && SupportedSet.Contains(code) ? code : FallbackBucket;
        }
    }

    // Exact 0.68 MonthlyLeaderboardCloudSave (RID 2129-2134): player profile, season bounds & closed cups merge.
    [Serializable]
    public sealed class MonthlyLeaderboardCloudState
    {
        public string ownerUid;
        public string seasonId;
        public long opening;
        public long end;
        public int score;
        public int wins;
        public string country;
        public string countryBucket;
        public int closedCupsVersion;
        public string closedCupsSeasonId;
        public int totalCup;
        public int highestCup;
        public long updatedAtMs;

        internal MonthlyLeaderboardCloudState Copy() => (MonthlyLeaderboardCloudState)MemberwiseClone();
    }

    public static class MonthlyLeaderboardCloudSave
    {
        public const int ClosedCupsSchemaVersion = 2; // RID 2133: cmp w8, #2

        public static bool IsSeasonId(string id) =>
            MonthlySeasonTime.TryGetCalendarBounds(id, out _, out _);

        public static bool HasSeason(MonthlyLeaderboardCloudState state) =>
            state != null && IsSeasonId(state.seasonId);

        public static bool HasClosedCups(MonthlyLeaderboardCloudState state) =>
            state != null && state.closedCupsVersion == ClosedCupsSchemaVersion &&
            IsSeasonId(state.closedCupsSeasonId);

        public static bool IsUsable(MonthlyLeaderboardCloudState state, string expectedOwnerUid)
        {
            if (state == null || string.IsNullOrEmpty(expectedOwnerUid) ||
                !string.Equals(state.ownerUid, expectedOwnerUid, StringComparison.Ordinal))
                return false;
            return HasSeason(state) ||
                !string.IsNullOrEmpty(MonthlyLeaderboardCountryConfig.NormalizeCountryCode(state.country)) ||
                HasClosedCups(state);
        }

        // RID 2130 MonthlyLeaderboardCloudSave.PreferCloud
        public static bool PreferCloud(MonthlyLeaderboardCloudState local, MonthlyLeaderboardCloudState cloud)
        {
            if (cloud == null) return false;
            if (local == null) return true;
            bool localSeason = HasSeason(local);
            bool cloudSeason = HasSeason(cloud);
            if (cloudSeason != localSeason) return cloudSeason;
            if (cloudSeason)
            {
                int cmp = string.CompareOrdinal(cloud.seasonId, local.seasonId);
                if (cmp != 0) return cmp > 0;
            }
            if (cloud.score < local.score && cloud.wins < local.wins) return false;
            if (cloud.score > local.score || cloud.wins > local.wins) return true;
            return cloud.updatedAtMs > local.updatedAtMs;
        }

        // RID 2129 MonthlyLeaderboardCloudSave.Merge
        public static MonthlyLeaderboardCloudState Merge(
            MonthlyLeaderboardCloudState local,
            MonthlyLeaderboardCloudState cloud,
            string expectedOwnerUid)
        {
            var validLocal = IsUsable(local, expectedOwnerUid) ? local : null;
            var validCloud = IsUsable(cloud, expectedOwnerUid) ? cloud : null;
            if (validLocal == null && validCloud == null) return null;

            bool pickCloud = PreferCloud(validLocal, validCloud);
            var primary = (pickCloud ? validCloud : validLocal).Copy();
            var secondary = pickCloud ? validLocal : validCloud;

            string normCountry = MonthlyLeaderboardCountryConfig.NormalizeCountryCode(primary.country);
            if (string.IsNullOrEmpty(normCountry) && secondary != null)
                normCountry = MonthlyLeaderboardCountryConfig.NormalizeCountryCode(secondary.country);
            primary.country = normCountry;
            primary.countryBucket = string.IsNullOrEmpty(normCountry)
                ? MonthlyLeaderboardCountryConfig.FallbackBucket
                : MonthlyLeaderboardCountryConfig.GetCountryBucket(normCountry);

            if (HasSeason(primary))
            {
                if (!MonthlySeasonTime.HasValidBounds(primary.seasonId, primary.opening, primary.end))
                {
                    if (secondary != null && string.Equals(secondary.seasonId, primary.seasonId, StringComparison.Ordinal) &&
                        MonthlySeasonTime.HasValidBounds(secondary.seasonId, secondary.opening, secondary.end))
                    {
                        primary.opening = secondary.opening;
                        primary.end = secondary.end;
                    }
                    else
                    {
                        MonthlySeasonTime.RepairBounds(primary.seasonId, ref primary.opening, ref primary.end, FlowGame.SeasonBreakHours);
                    }
                }
            }

            // Merge closedCups (RID 2129 lines 020a2728..020a27bc): choose newer closedCupsSeasonId or higher cumulative cups.
            bool localClosed = HasClosedCups(validLocal);
            bool cloudClosed = HasClosedCups(validCloud);
            MonthlyLeaderboardCloudState closedSource = null;
            if (localClosed && cloudClosed)
            {
                int cmp = string.CompareOrdinal(validCloud.closedCupsSeasonId, validLocal.closedCupsSeasonId);
                closedSource = cmp > 0 ? validCloud : cmp < 0 ? validLocal :
                    (validCloud.totalCup > validLocal.totalCup || validCloud.highestCup > validLocal.highestCup ? validCloud : validLocal);
            }
            else if (cloudClosed) closedSource = validCloud;
            else if (localClosed) closedSource = validLocal;

            if (closedSource != null)
            {
                primary.closedCupsVersion = ClosedCupsSchemaVersion;
                primary.closedCupsSeasonId = closedSource.closedCupsSeasonId;
                primary.totalCup = Math.Max(0, closedSource.totalCup);
                primary.highestCup = Math.Max(0, Math.Max(closedSource.highestCup, primary.score));
            }
            else
            {
                primary.totalCup = Math.Max(primary.totalCup, secondary?.totalCup ?? 0);
                primary.highestCup = Math.Max(primary.score, Math.Max(primary.highestCup, secondary?.highestCup ?? 0));
            }
            return primary;
        }
    }

    public sealed partial class FlowGame
    {
        // Cumulative & best season cups mirroring MonthlyLeaderboardProfile.totalCup & highestCup.
        internal int MonthlyTotalCups
        {
            get
            {
                long total = Math.Max(0, MonthlyScore);
                if (Live?.seasons != null)
                    foreach (var s in Live.seasons)
                        if (VisibleRankSeason(s) && s.month != MonthlySeason)
                            total += Math.Max(0, s.score);
                return (int)Math.Min(int.MaxValue, total);
            }
        }

        internal int MonthlyHighestCups
        {
            get
            {
                int best = Math.Max(0, MonthlyScore);
                if (Live?.seasons != null)
                    foreach (var s in Live.seasons)
                        if (VisibleRankSeason(s))
                            best = Math.Max(best, s.score);
                return best;
            }
        }

        internal MonthlyLeaderboardCloudState ExportMonthlyCloudState()
        {
            string uid = MonthlyOwner() ?? "";
            string rawCountry = (LeaderboardBackend as IMonthlyStandingsBackend)?.Country
                ?? (LeaderboardBackend as IMonthlyPassBackend)?.Country ?? "";
            string norm = MonthlyLeaderboardCountryConfig.NormalizeCountryCode(rawCountry);
            string closedSeason = Live?.seasons != null && Live.seasons.Count > 0 ? Live.seasons[0].month : "";
            bool hasClosed = MonthlyLeaderboardCloudSave.IsSeasonId(closedSeason);
            return new MonthlyLeaderboardCloudState
            {
                ownerUid = uid,
                seasonId = MonthlySeason ?? "",
                opening = MonthlyOpening,
                end = MonthlyEnd,
                score = MonthlyScore,
                wins = MonthlyWins,
                country = norm,
                countryBucket = MonthlyLeaderboardCountryConfig.GetCountryBucket(norm),
                closedCupsVersion = hasClosed ? MonthlyLeaderboardCloudSave.ClosedCupsSchemaVersion : 0,
                closedCupsSeasonId = hasClosed ? closedSeason : "",
                totalCup = MonthlyTotalCups,
                highestCup = MonthlyHighestCups,
                updatedAtMs = MonthlyNowMs
            };
        }
    }
}
