using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FLow
{
    public sealed partial class FlowGame
    {
        private const string RankKey = "FLow.Rank.Cleared";
        internal int RankedLevel { get; private set; }

        private void InitializeRank()
        {
            // Old saves have no separate record of consecutive campaign clears.
            RankedLevel = Mathf.Clamp(PlayerPrefs.GetInt(RankKey, highestLevel - 1), 0, FlowLevelRepository.MaxLevel);
            PlayerPrefs.SetInt(RankKey, RankedLevel);
            PlayerPrefs.Save();
        }

        private void RecordRankWin()
        {
            if (levelNumber != RankedLevel + 1) return;
            RankedLevel = levelNumber;
            PlayerPrefs.SetInt(RankKey, RankedLevel);
        }
    }

    public sealed partial class FlowUI
    {
        private const int VisibleRanks = 7;
        private readonly List<(string name, int level, bool self)> ranks = new List<(string, int, bool)>();
        private readonly List<Action<int>> rankCells = new List<Action<int>>();
        private RectTransform rankArea, rankList, localProgress;
        private ScrollRect rankScroll;
        private Text myRank, clearedLevel, rankStatus, refreshLabel, nextRankGoal;
        private int firstRank = -1;
        private bool rankPreview;
        private readonly Color rankInk = FromHex("613719");

        private Text RankText(Transform parent, string name, string value, float left, float right, int size = 24)
        {
            var label = AddText(parent, name, value, size, FontStyle.Bold, rankInk, TextAnchor.MiddleCenter);
            label.supportRichText = false;
            label.resizeTextForBestFit = true;
            label.resizeTextMaxSize = size;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            Place(label.rectTransform, left, .06f, right, .94f);
            return label;
        }

        private void BuildRank()
        {
            var overlay = NewRect("Rank overlay", contentArea);
            Stretch(overlay);
            var dim = AddImage(overlay, "Backdrop", new Color(.12f,.08f,.06f,.67f), false);
            Stretch(dim.rectTransform);
            dim.raycastTarget = true;
            rankArea = NewRect("Rank area", overlay);
            Place(rankArea, .04f, .08f, .96f, .92f);
            var frame = RewardFrame(rankArea, "Campaign ranking", "Leaderboard");
            AddFrameClose(frame, "Close rank");
            var summary = AddImageBox(frame, "Your progress", .067f,.737f,.933f,.815f,FromHex("FFEBB4"));
            myRank = RankText(summary, "Your rank", "", 0,.46f);
            clearedLevel = RankText(summary, "Level cleared", "", .46f,1);
            var header = NewRect("Rank headings",frame);
            Place(header,.067f,.676f,.933f,.734f);
            RankText(header,"Rank column","Rank",0,.19f,21);
            RankText(header,"Player column","Player",.23f,.69f,21);
            RankText(header,"Level column","Level",.79f,1,21);

            var viewport = AddImage(frame, "Rank viewport", Color.clear, false);
            Place(viewport.rectTransform,.067f,.187f,.933f,.676f);
            viewport.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();
            rankList = NewRect("Rank rows",viewport.transform);
            rankScroll = viewport.gameObject.AddComponent<ScrollRect>();
            rankScroll.viewport = viewport.rectTransform;
            rankScroll.content = rankList;
            rankScroll.horizontal = false;
            rankScroll.movementType = ScrollRect.MovementType.Clamped;
            rankScroll.scrollSensitivity = 45;
            rankScroll.onValueChanged.AddListener(_ => RenderRanks());
            for (int i = 0; i <= VisibleRanks; i++) BuildRankCell();
            localProgress = NewRect("Local campaign", frame);
            Place(localProgress,.09f,.23f,.91f,.59f);
            var trophy = AddImage(localProgress,"Campaign trophy",Color.white,false);
            trophy.sprite = LoadFlowSprite("HomeRank");
            trophy.preserveAspect = true;
            Place(trophy.rectTransform,.31f,.35f,.69f,.98f);
            nextRankGoal = RankText(localProgress,"Rank goal","",0,1,26);
            Place(nextRankGoal.rectTransform,0,0,1,.35f);
            rankStatus = RankText(frame, "Ranking status", "", .08f,.92f,21);
            Place(rankStatus.rectTransform,.08f,.147f,.92f,.193f);
            if (game.TestMode)
            {
                var preview = AddHomeControl(frame,"Preview rankings",null,"Preview",.31f,.055f,.69f,.144f,
                    HomeTone.Lime, () => ShowRanks(!rankPreview));
                refreshLabel = preview.GetComponentInChildren<Text>();
            }
            else
            {
                Place(rankStatus.rectTransform,.08f,.07f,.92f,.16f);
            }
            featurePanels.Add(overlay);
            overlay.gameObject.SetActive(false);
        }

        private void BuildRankCell()
        {
            var row = AddImageBox(rankList,"Rank row",0,0,1,1,Color.white);
            var bg = row.GetComponent<Image>();
            var badge = AddImageBox(row,"Medal",.035f,.055f,.155f,.945f,Color.clear);
            var medal = badge.GetComponent<Image>();
            var place = RankText(badge,"Position","",0,1,25);
            var icon = NewRect("Avatar", row);
            Place(icon,.20f,0,.33f,1);
            var slime = FramedAvatar(icon);
            var player = RankText(row,"Player","",.35f,.78f);
            player.alignment = TextAnchor.MiddleLeft;
            var level = RankText(row,"Level cleared","",.79f,1,26);
            rankCells.Add(index =>
            {
                row.gameObject.SetActive(index < ranks.Count);
                if (!row.gameObject.activeSelf) return;
                float pitch = 1f / Mathf.Max(VisibleRanks, ranks.Count);
                Place(row,0,1 - (index + .94f) * pitch,1,1 - (index + .04f) * pitch);
                var (name, score, self) = ranks[index];
                int position = rankPreview ? index + 1 : 0;
                if (self) ShowSavedPortrait(slime);
                else slime.Set(1 + index % 10,0,null);
                bg.color = self ? FromHex("B5F47F") : index % 2 == 0 ? FromHex("FFF5DA") : FromHex("FFE6B5");
                medal.color = position switch {
                    1 => FromHex("FFBF13"), 2 => FromHex("C4D4EF"), 3 => FromHex("EAA071"), _ => Color.clear
                };
                place.text = position == 0 ? "–" : position.ToString();
                player.text = self ? ProfileName : name;
                player.color = self ? FromHex(NameColors[ProfileColor]) : rankInk;
                level.text = score.ToString();
            });
        }

        private void OpenRank()
        {
            if (!game.RankUnlocked) return;
            OpenFeature(rankArea);
            ShowRanks(false);
        }

        private void ShowRanks(bool preview)
        {
            rankPreview = preview && game.TestMode;
            localProgress.gameObject.SetActive(!rankPreview);
            nextRankGoal.text = game.RankedLevel >= FlowLevelRepository.MaxLevel
                ? "Campaign complete!" : "Clear Level " + (game.RankedLevel + 1) + " to advance";
            ranks.Clear();
            ranks.Add(("You",game.RankedLevel,true));
            if (rankPreview)
            {
                // Local UI fixtures only. Never stored or used for campaign progress.
                for (int i = 1; i < 50; i++)
                    ranks.Add(("Test player " + i, Mathf.Max(1, 150 - i * 3), false));
                ranks.Sort((a,b) => b.level.CompareTo(a.level));
            }
            myRank.text = rankPreview ? "Preview  #" + (ranks.FindIndex(r => r.self) + 1) : "Your rank  –";
            clearedLevel.text = "Level cleared  " + game.RankedLevel;
            rankStatus.text = rankPreview ? "TEST ONLY • Sample rankings" : "Online rankings unavailable";
            if (refreshLabel) refreshLabel.text = rankPreview ? "Back" : "Preview";
            rankScroll.StopMovement();
            Place(rankList,0,1 - Mathf.Max(1f, ranks.Count / (float)VisibleRanks),1,1);
            rankList.pivot = Vector2.up;
            rankList.anchoredPosition = Vector2.zero;
            firstRank = -1;
            RenderRanks();
        }

        private void RenderRanks()
        {
            float height = rankScroll.viewport.rect.height;
            int first = height <= 0 ? 0 : Mathf.Clamp(Mathf.FloorToInt(rankList.anchoredPosition.y * VisibleRanks / height + .0001f),
                0, Mathf.Max(0, ranks.Count - VisibleRanks));
            if (first != firstRank)
            {
                firstRank = first;
                for (int i = 0; i < rankCells.Count; i++) rankCells[i](first + i);
            }
        }
    }
}
