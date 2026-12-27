using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FLow
{
    public sealed partial class FlowGame
    {
        private const string RankKey = "FLow.Rank.Cleared";
        private const string MonthlyScoreKey = "FLow.MonthlyLeaderboard.Score";
        private const string MonthlyWinsKey = "FLow.MonthlyLeaderboard.Wins";
        private const string MonthlyKey = "FLow.MonthlyLeaderboard.Month";
        private const string MonthlyAttemptLevelKey = "FLow.MonthlyLeaderboard.AttemptLevel";
        private const string MonthlyAttemptCountKey = "FLow.MonthlyLeaderboard.AttemptCount";
        private const string LeaderboardTutorialKey = "FLow.Tutorial.Leaderboard";

        // LeaderboardConfig (sharedassets1.assets pid 2695):
        // unlockCompletedLevel = 29 -> FirstScoredLevel = 30 (RID 1966), seasonBreakHours = 4,
        // snapshotRefreshSeconds = 900, minimumRefreshSeconds = 5, playerNameMaxCharacters = 12.
        internal const int FirstMonthlyScoredLevel = 30;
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
            if (attemptCount <= 0) return 0;
            int capped = Math.Min(attemptCount, 4);
            switch (difficulty)
            {
                case 0: return capped == 1 ? 2 : 1;
                case 1: return Math.Max(2, 5 - capped);
                case 2: return 7 - capped;
                default: return capped == 1 ? 2 : 1;
            }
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
            int prevLevel = PlayerPrefs.GetInt(MonthlyAttemptLevelKey, 0);
            int prevCount = PlayerPrefs.GetInt(MonthlyAttemptCountKey, 0);
            MonthlyAttemptCount = prevLevel == level ? Math.Max(1, prevCount + 1) : 1;
            PlayerPrefs.SetInt(MonthlyAttemptLevelKey, level);
            PlayerPrefs.SetInt(MonthlyAttemptCountKey, MonthlyAttemptCount);
        }

        private void RefreshMonthlyLeaderboard()
        {
            string month = DateTime.UtcNow.ToString("yyyy-MM");
            if (!PlayerPrefs.HasKey(MonthlyKey)) PlayerPrefs.SetString(MonthlyKey, month);
            MonthlySeason = PlayerPrefs.GetString(MonthlyKey, month);
            if (MonthlySeason != month)
            {
                ArchiveRank(MonthlySeason, PlayerPrefs.GetInt(MonthlyScoreKey, 0));
                MonthlySeason = month;
                PlayerPrefs.SetString(MonthlyKey, month);
                PlayerPrefs.SetInt(MonthlyScoreKey, 0);
                PlayerPrefs.SetInt(MonthlyWinsKey, 0);
                SaveEvents();
            }
            MonthlyScore = Mathf.Max(0, PlayerPrefs.GetInt(MonthlyScoreKey, 0));
            MonthlyWins = Mathf.Max(0, PlayerPrefs.GetInt(MonthlyWinsKey, 0));
            int savedLevel = PlayerPrefs.GetInt(MonthlyAttemptLevelKey, 0);
            MonthlyAttemptCount = savedLevel == levelNumber ? Math.Max(0, PlayerPrefs.GetInt(MonthlyAttemptCountKey, 0)) : 0;
        }

        private void RecordMonthlyWin()
        {
            RefreshMonthlyLeaderboard();
            // RID 1966: MonthlyLeaderboardClient.RecordLevelPassedInternal requires level >= 30 and attempt >= 1.
            if (levelNumber < FirstMonthlyScoredLevel) return;
            int attempt = Math.Max(1, MonthlyAttemptCount);
            int points = MonthlyLeaderboardScore(Difficulty, attempt);
            MonthlyScore += points;
            MonthlyWins++;
            MonthlyAttemptCount = 0;
            PlayerPrefs.SetInt(MonthlyScoreKey, MonthlyScore);
            PlayerPrefs.SetInt(MonthlyWinsKey, MonthlyWins);
            PlayerPrefs.SetInt(MonthlyAttemptCountKey, 0);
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
        private Text rankSeason;
        private Text rankSummary;
        private RectTransform pinnedRank;
        private Button worldTabBtn, countryTabBtn;
        private bool rankWorldTab = true;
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
            AddImageBox(frame, "Panel", .008f, .008f, .992f, .99f, FromHex("2B5595"));
            var header = AddImage(frame, "Header", Color.white, false);
            header.sprite = RankSurface("A1C1F0", "4F80C7", 480, 90, 19);
            Place(header.rectTransform, .008f, .88f, .992f, .996f);
            AddImageBox(frame, "Gold trim", .13f, .983f, .87f, .993f, FromHex("FFBD16"));
            var title = ProfileText(frame, "Title", "Leaderboard", .148f, .888f, .852f, .982f, 42);
            title.color = FromHex("FFDE39");
            var stroke = title.gameObject.AddComponent<Outline>();
            stroke.effectColor = FromHex("9A4113");
            stroke.effectDistance = new Vector2(2, -2);
            AddIconButton(frame, "Close rank", closeIcon, .854f, .875f, 1, .997f, CloseFeatures);

            var board = NewRect("Monthly standings", frame);
            Place(board, .056f, .022f, .944f, .867f);
            worldTabBtn = AddHomeControl(board, "World tab", null, "World", .02f, .915f, .49f, .995f, HomeTone.Lime, () =>
            {
                rankWorldTab = true;
                RefreshRankRows();
            });
            countryTabBtn = AddHomeControl(board, "Country tab", null, "Country", .51f, .915f, .98f, .995f, HomeTone.White, () =>
            {
                rankWorldTab = false;
                RefreshRankRows();
            });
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
            pinnedRank = NewRect("Current player", board);
            Place(pinnedRank, 0, 0, 1, .096f);
            currentPlayerRow = BuildRankCell(pinnedRank);
            rankSummary = ProfileText(board, "Your wins", "", 0, 0, 1, .105f, 22);
            rankSummary.color = Color.white;
            rankScroll.onValueChanged.AddListener(_ => UpdateRankFooter());

            var info = AddImageBox(frame, "Rank details", .056f, .04f, .944f, .85f, FromHex("E0EFFF"));
            ProfileText(info, "Rules", "Monthly Leaderboard (Lv 30+)", .03f, .91f, .97f, .99f, 28);
            rankSeason = ProfileText(info, "Season", "", .03f, .845f, .97f, .91f, 21);
            ProfileText(info, "Scoring", "Normal 2/1 • Hard 4/3/2 • Extreme 6/5/4/3 pts", .03f, .765f, .97f, .845f, 19);
            ProfileText(info, "Rewards", "Top 10 World Rewards", .03f, .695f, .97f, .765f, 23);
            for (int r = 1; r <= 10; r++)
            {
                float rowH = .050f;
                float topY = .685f - (r - 1) * .054f;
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
                .06f, .24f, .94f, .76f, 22);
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

        private Action<int> BuildRankCell(RectTransform parent)
        {
            var bg = AddImage(parent, "Rank card", Color.white, false);
            Stretch(bg.rectTransform);
            var shadow = bg.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(.03f, .1f, .27f, .56f);
            shadow.effectDistance = Vector2.down * 3;
            var medal = NewRect("Medal", parent);
            Place(medal, .025f, .07f, .122f, .97f);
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
            return index =>
            {
                var (name, score, self) = ranks[index];
                special.enabled = self && (ProfileAvatar == 25 || ProfileAvatar == 26);
                slime.Root.gameObject.SetActive(!special.enabled);
                if (special.enabled) special.sprite = SpecialAvatar(ProfileAvatar);
                else slime.SetSpecies(self ? ProfileAvatar : 1 + index % 10, FromHex("86E9D1"), false);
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
                    rim.color = ink;
                    ring.color = FromHex(index == 0 ? "FFF791" : index == 1 ? "FFFFFF" : "FFDF92");
                    center.color = FromHex(index == 0 ? "FFC018" : index == 1 ? "B8CFF3" : "EE8A37");
                    ribbon.color = FromHex(index == 0 ? "FF4557" : index == 1 ? "37DBFE" : "54D58D");
                }
                place.rectTransform.anchoredPosition = index < 3 ? Vector2.up * 4 : Vector2.zero;
                place.fontSize = place.resizeTextMaxSize = index < 3 ? 24 : 30;
                place.text = (index + 1).ToString();
                place.color = self && index >= 3 ? FromHex("194C10") : ink;
                player.text = self ? ProfileName : name;
                player.color = caption.color = self ? FromHex("174C10") : ink;
                chip.GetComponent<Image>().color = self ? FromHex("469A00") : new Color(ink.r, ink.g, ink.b, .29f);
                outline.effectColor = self ? FromHex("336700") : ink;
                points.text = score.ToString("N0");
            };
        }

        private void OpenRank()
        {
            if (!game.RankUnlocked) return;
            OpenFeature(rankArea);
            showRankDetails(false);
            rankSeason.text = DateTime.UtcNow.ToString("MMMM yyyy", System.Globalization.CultureInfo.InvariantCulture);
            RefreshRankRows();
            if (rankTutorialOverlay != null)
                rankTutorialOverlay.gameObject.SetActive(!game.LeaderboardTutorialSeen);
        }

        private void RefreshRankRows()
        {
            if (worldTabBtn != null && countryTabBtn != null)
            {
                worldTabBtn.GetComponent<Image>().sprite = homeSkins[(int)(rankWorldTab ? HomeTone.Lime : HomeTone.White)];
                countryTabBtn.GetComponent<Image>().sprite = homeSkins[(int)(!rankWorldTab ? HomeTone.Lime : HomeTone.White)];
            }
            if (FlowGame.LeaderboardBackend != null && FlowGame.LeaderboardBackend.IsOnline)
            {
                FlowGame.LeaderboardBackend.RequestStandings(game.MonthlySeason, rankWorldTab, game.MonthlyScore, BindRankRoster);
                return;
            }
            var roster = new List<(string name, int score, bool self)> { ("You", game.MonthlyScore, true) };
            int offset = rankWorldTab ? 0 : 10;
            for (int i = 0; i < 10; i++)
            {
                int baseScore = FlowGame.OfflineRivalScore(game.MonthlySeason, i);
                int score = rankWorldTab ? baseScore : Mathf.Max(1, baseScore - 8);
                roster.Add(((rankWorldTab ? "Slime Scout " : "Local Slime ") + (i + 1 + offset), score, false));
            }
            BindRankRoster(roster);
        }

        private void BindRankRoster(List<(string name, int score, bool self)> roster)
        {
            ranks.Clear();
            ranks.AddRange(roster);
            ranks.Sort((a, b) => a.score == b.score ? b.self.CompareTo(a.self) : b.score.CompareTo(a.score));

            int count = ranks.Count;
            rankScroll.StopMovement();
            Place(rankList, 0, 1 - count / (float)VisibleRows, 1, 1);
            rankList.anchoredPosition = Vector2.zero;
            while (rankCells.Count < ranks.Count)
            {
                int i = rankCells.Count;
                var row = NewRect("Rank row", rankList);
                Place(row, 0, 1 - (i + .95f) / count, 1, 1 - (i + .05f) / count);
                rankCells.Add(BuildRankCell(row));
            }
            for (int i = 0; i < ranks.Count; i++) rankCells[i](i);
            playerIndex = ranks.FindIndex(r => r.self);
            if (playerIndex >= 0) currentPlayerRow(playerIndex);
            string mode = (FlowGame.LeaderboardBackend != null && FlowGame.LeaderboardBackend.IsOnline) ? "Online" : "Offline";
            string scope = rankWorldTab ? "World" : "Country";
            rankSummary.text = FlowGame.IsLeaderboardSeasonBreak(DateTime.UtcNow)
                ? "The season has ended. Wait for new season."
                : $"Wins: {game.MonthlyWins}  •  {game.MonthlyScore} pts  •  {scope} ({mode})";
            UpdateRankFooter();
        }

        private void UpdateRankFooter()
        {
            float height = rankScroll.viewport.rect.height;
            float first = height > 0 ? rankList.anchoredPosition.y * VisibleRows / height : 0;
            int row = playerIndex;
            bool visible = (row + .05f >= first && row + .95f <= first + VisibleRows);
            pinnedRank.gameObject.SetActive(!visible);
            rankSummary.gameObject.SetActive(visible);
        }
    }
}
