using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FLow
{
    public sealed partial class FlowUI
    {
        private readonly Dictionary<int,Sprite> foodPrizeArt = new Dictionary<int,Sprite>();
        private Sprite foodCookie;
        private RectTransform foodHomeIcon, foodArea, foodBar, foodGoldSlot, foodTutorialOverlay;
        private FlowSpinMesh foodHeaderFlag, foodReceiptFx, foodReceiptFlag;
        private Button foodButton;
        private Text foodTag, foodClock, foodTotal, foodProgress;
        private ScrollRect foodScroll;
        private readonly List<Image> foodSteps = new List<Image>();
        private readonly List<(Image card, Text status)> foodRows = new List<(Image,Text)>();
        private int displayedFoodStage = -1;
        private const int FoodVisibleRows = 4;

        private Image FoodPicture(Transform parent, string name, Sprite art, float x, float y, float right, float top)
        {
            var image = AddImage(parent,name,Color.white,false);
            image.sprite = art;
            image.preserveAspect = true;
            Place(image.rectTransform,x,y,right,top);
            return image;
        }

        private Sprite FoodPrizeIcon(int type)
        {
            if (!foodPrizeArt.TryGetValue(type,out var sprite))
            {
                string asset = type switch
                {
                    1 => "Coin", 3 => "Infinite", 8 => "Slot", 9 => "Pick",
                    10 => "Ufo", 11 => "Blaster", 17 => "Speed",
                    _ => throw new ArgumentOutOfRangeException(nameof(type))
                };
                foodPrizeArt[type] = sprite = LoadFlowSprite("BattlePass/" + asset);
            }
            return sprite;
        }

        private void BuildFoodStreak()
        {
            var hit = AddImage(home,"Food Streak",Color.clear,false);
            Place(hit.rectTransform,.78f,.825f,.96f,.915f);
            var badge = NewRect("Food badge",hit.transform);
            var plate = HomeBadgeFrame(badge,"Food caption");
            foodHomeIcon = FoodPicture(badge,"Cookie",foodCookie,.16f,.24f,.84f,1.04f).rectTransform;
            plate.SetAsLastSibling();
            ProfileText(plate,"Event","Food Streak",.025f,0,.975f,1,24);
            var tag = AddImageBox(badge,"Multiplier",.66f,.70f,1.04f,.96f,FromHex("D83913"));
            ProfileShadow(tag.GetComponent<Image>(),2);
            foodTag = ProfileText(tag,"Factor","",.04f,0,.96f,1,21);
            foodTag.color = Color.white;
            var button = AddPressButton(hit,OpenFoodStreak);
            ConfigureHomeIcon(button);
            foodButton = button;
            hit.gameObject.SetActive(game.FoodUnlocked);
        }

        private void RefreshFoodHome()
        {
            foodButton.gameObject.SetActive(game.FoodUnlocked);
            if (!game.FoodUnlocked) return;
            foodTag.text = game.FoodComplete ? "Done" : "×" + game.FoodFactor;
            if (foodArea != null && foodArea.gameObject.activeInHierarchy) RefreshFoodPanel();
        }

        private void TickFoodStreak()
        {
            if (foodHomeIcon && foodHomeIcon.gameObject.activeInHierarchy)
            {
                float t = Mathf.Repeat(Time.unscaledTime,3.4f);
                float bounce = t < .8f ? Mathf.Sin(t * Mathf.PI / .8f) : 0;
                foodHomeIcon.localRotation = Quaternion.Euler(0,0,bounce*12f*Mathf.Sin(t*9));
                foodHomeIcon.localScale = Vector3.one*(1+.09f*bounce);
            }
        }

        private void OpenFoodStreak()
        {
            if (!game.FoodUnlocked) return;
            game.RefreshFoodStreak();
            if (foodArea == null) BuildFoodPanel();
            OpenFeature(foodArea,foodGoldSlot);
            displayedFoodStage = -1;
            RefreshFoodPanel();
            if (foodTutorialOverlay != null)
                foodTutorialOverlay.gameObject.SetActive(!game.FoodStreakTutorialSeen);
        }

        private void BuildFoodPanel()
        {
            var overlay = NewRect("Food Streak overlay",contentArea);
            Stretch(overlay);
            var shade = AddImage(overlay,"Dim",new Color(.16f,.08f,.12f,.7f),false);
            Stretch(shade.rectTransform);
            shade.raycastTarget = true;
            foodArea = NewRect("Food Streak area",overlay);
            Place(foodArea,.03f,.015f,.97f,.894f);
            var frame = RewardFrame(foodArea,"Food Streak panel","Food Streak");
            frame.GetComponent<AspectRatioFitter>().aspectRatio = 492f/842f;
            AddFrameClose(frame,"Close Food Streak");
            foodGoldSlot = PopupGoldSlot(overlay);
            var body = NewRect("Food content",frame);
            Place(body,.077f,.078f,.923f,.82f);
            var header = AddImageBox(body,"Cookie score",0,.79f,1,1,FromHex("9E441F"));
            var panelBarSp = EventSprite("StreakPanelBar");
            if (panelBarSp != null) { var img = header.GetComponent<Image>(); img.sprite = panelBarSp; img.color = Color.white; }
            FoodPicture(header,"Cookie",EventSprite("StreakCookieBig") ?? foodCookie,.01f,.07f,.25f,.97f);
            if (Resources.Load<TextAsset>("Flow/Events/StreakFlagactive") != null)
            {
                var flagRect = NewRect("Streak flag", header);
                Place(flagRect, .82f, .52f, .98f, 1.02f);
                foodHeaderFlag = flagRect.gameObject.AddComponent<FlowSpinMesh>();
                foodHeaderFlag.Clip("Flow/Events/StreakFlag", "active", 120f);
            }
            foodTotal = ProfileText(header,"Cookies","",.265f,.5f,.975f,.985f,31,TextAnchor.MiddleLeft);
            foodTotal.color = FromHex("FFED89");
            var track = AddImageBox(header,"Progress",.25f,.10f,.96f,.49f,FromHex("572733"));
            var progBg = EventSprite("StreakProgBg");
            if (progBg != null) { var img = track.GetComponent<Image>(); img.sprite = progBg; img.color = Color.white; }
            foodBar = AddImageBox(track,"Fill",.015f,.09f,.985f,.91f,FromHex("89D02D"));
            var progFill = EventSprite("StreakProgFill");
            if (progFill != null) { var img = foodBar.GetComponent<Image>(); img.sprite = progFill; img.color = Color.white; }
            foodProgress = ProfileText(track,"Count","",.015f,0,.985f,1,24);
            foodProgress.color = Color.white;
            var outline = foodProgress.gameObject.AddComponent<Outline>();
            outline.effectColor = FromHex("54301A");
            outline.effectDistance = new Vector2(1.5f,-1.5f);
            var clockSlot = AddImageBox(body, "ClockSlot", .12f, .718f, .88f, .786f, Color.clear);
            var timeSp = EventSprite("StreakTimeSlot");
            if (timeSp != null) { var img = clockSlot.GetComponent<Image>(); img.sprite = timeSp; img.color = Color.white; }
            foodClock = ProfileText(clockSlot,"Time left","",0,0,1,1,23);
            for (int i=0; i<FlowGame.FoodFactors.Length; i++)
            {
                float x = i/(float)FlowGame.FoodFactors.Length;
                var step = AddImageBox(body,"Multiplier",x+.006f,.635f,x+.194f,.712f,Color.white);
                ProfileText(step,"Factor","×"+FlowGame.FoodFactors[i],.01f,0,.99f,1,25);
                foodSteps.Add(step.GetComponent<Image>());
            }
            ProfileText(body,"Rules","Consecutive wins multiply your cookies!",0,.565f,1,.635f,23);
            var viewport = AddImage(body,"Food milestones",FromHex("AC622D"));
            Place(viewport.rectTransform,0,.073f,1,.561f);
            viewport.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();
            foodScroll = viewport.gameObject.AddComponent<ScrollRect>();
            foodScroll.viewport = viewport.rectTransform;
            foodScroll.horizontal = false;
            foodScroll.scrollSensitivity = 50;
            foodScroll.movementType = ScrollRect.MovementType.Clamped;
            foodScroll.content = NewRect("Milestones",viewport.transform);
            int count = FlowGame.FoodMilestones.Length;
            for (int i=0; i<count; i++)
            {
                var goal = FlowGame.FoodMilestones[i];
                var row = AddImageBox(foodScroll.content,"Milestone "+(i+1),.012f,1-(i+.956f)/count,.988f,1-(i+.044f)/count,Color.white);
                ProfileText(row,"Stage",(i+1).ToString(),0,.02f,.118f,.98f,27);
                FoodPicture(row,"Cookies",foodCookie,.116f,.15f,.206f,.85f);
                ProfileText(row,"Cost",goal.Cost.ToString(),.221f,0,.367f,1,24,TextAnchor.MiddleLeft);
                for (int j=0; j<goal.Rewards.Length; j++)
                {
                    var prize = goal.Rewards[j];
                    float x = goal.Rewards.Length==1 ? .47f : .36f+j*.205f;
                    FoodPicture(row,"Reward",FoodPrizeIcon(prize.Type),x, .36f,x+.19f,.97f);
                    string amount = prize.Type == 3 || prize.Type == 17 ? prize.Amount+"m" : "×"+prize.Amount;
                    ProfileText(row,"Amount",amount,x,-.02f,x+.19f,.416f,21);
                }
                var status = ProfileText(row,"Status","",.769f,0,.988f,1,21);
                foodRows.Add((row.GetComponent<Image>(),status));
            }
            ProfileText(body,"Hint","Scroll for more  •  Rewards auto-collected",0,0,1,.071f,22);

            // FoodStreakTutorial overlay (mirrors RID 13092/13398) + Help button.
            foodTutorialOverlay = AddImageBox(frame, "Food Streak tutorial", .05f, .14f, .95f, .83f, new Color(.22f, .09f, .06f, .96f));
            var tutCard = AddImageBox(foodTutorialOverlay, "Card", .03f, .03f, .97f, .97f, FromHex("FFF6DE"));
            ProfileText(tutCard, "Heading", "Food Streak!", .05f, .80f, .95f, .95f, 32);
            if (Resources.Load<TextAsset>("Flow/Events/StreakWarnx100") != null)
            {
                var preview = NewRect("Streak preview", tutCard);
                Place(preview, .22f, .50f, .78f, .80f);
                preview.gameObject.AddComponent<FlowSpinMesh>().Clip("Flow/Events/StreakWarn", "x100", 520f);
            }
            ProfileText(tutCard, "Body",
                "Win consecutive levels to raise your cookie multiplier:\n×1 → ×5 → ×10 → ×25 → ×100!\n\n" +
                "Normal (+1), Hard (+3), Extreme (+5) base cookies.\n" +
                "Leaving or failing a level resets your streak multiplier.",
                .05f, .20f, .95f, .52f, 20);
            AddHomeControl(tutCard, "Got it", null, "Got It!", .22f, .04f, .78f, .18f, HomeTone.Lime, () =>
            {
                game.MarkFoodStreakTutorialSeen();
                foodTutorialOverlay.gameObject.SetActive(false);
            });
            foodTutorialOverlay.gameObject.SetActive(false);

            var help = AddIconButton(frame, "Food Streak info", settingsIcon, .02f, .865f, .14f, .975f,
                () => foodTutorialOverlay.gameObject.SetActive(!foodTutorialOverlay.gameObject.activeSelf));
            var face = AddImage(help.transform, "Info face", Color.white, false);
            face.sprite = BuildPassInfoFace();
            face.preserveAspect = true;
            Place(face.rectTransform, .13f, .314f, .87f, .744f);

            featurePanels.Add(overlay);
            overlay.gameObject.SetActive(false);
        }

        private void RefreshFoodPanel()
        {
            var time = TimeSpan.FromSeconds(game.FoodRemaining);
            foodClock.text = $"{game.FoodWins} wins    •    {(int)time.TotalHours:00}:{time.Minutes:00}:{time.Seconds:00} left";
            int stage = game.FoodStage;
            if (displayedFoodStage == stage) return;
            displayedFoodStage = stage;
            foodTotal.text = CookieCount(game.FoodScore);
            int cost = game.FoodComplete ? 1 : FlowGame.FoodMilestones[stage].Cost;
            float fill = game.FoodComplete ? 1 : game.FoodProgress/(float)cost;
            foodBar.gameObject.SetActive(fill>0);
            Place(foodBar,.015f,.09f,.015f+.97f*fill,.91f);
            foodProgress.text = game.FoodComplete ? "All rewards earned!" : $"{game.FoodProgress} / {cost}";
            for (int i=0; i<foodSteps.Count; i++)
                foodSteps[i].color = FromHex(FlowGame.FoodFactors[i]==game.FoodFactor ? "A7EC42" : "FFEBBC");
            for (int i=0; i<foodRows.Count; i++)
            {
                var (card,status) = foodRows[i];
                card.color = FromHex(i<stage ? "D8F7AC" : i==stage ? "FFDC65" : "FFF3D9");
                status.text = i<stage ? "Earned" : i==stage ? "Next" : "Locked";
                status.color = FromHex(i<stage ? "28742B" : i==stage ? "B4480A" : "966B59");
            }
            foodScroll.StopMovement();
            // Anchor the next row to the viewport so it stays aligned after a resize.
            int first = Math.Min(stage,foodRows.Count-FoodVisibleRows);
            float top = 1+first/(float)FoodVisibleRows;
            Place(foodScroll.content,0,top-foodRows.Count/(float)FoodVisibleRows,1,top);
        }

        private static string CookieCount(int amount) => amount==1 ? "1 cookie" : $"{amount:N0} cookies";

        private RectTransform foodReceipt, foodReceiptBody, foodWinLabel, foodReceiptItems;
        private Text foodWinAmount, foodReceiptTitle, foodReceiptScore;
        private int heldFoodGold;
        private bool foodReceiptDue;

        private void BuildFoodReceipt(RectTransform victoryPanel)
        {
            foodCookie = EventSprite("StreakCookie") ?? LoadFlowSprite("FoodStreak");
            foodWinLabel = NewRect("Win cookies",victoryPanel);
            Place(foodWinLabel,.51f,.747f,.916f,.835f);
            FoodPicture(foodWinLabel,"Cookie",foodCookie,0,0,.30f,1);
            foodWinAmount = ProfileText(foodWinLabel,"Points","",.30f,0,1,1,28);
            foodReceipt = NewRect("Food Streak reward popup",outcomeOverlay);
            Stretch(foodReceipt);
            var area = NewRect("Reward area",foodReceipt);
            Place(area,.085f,.09f,.915f,.883f);
            foodReceiptBody = RewardFrame(area,"Food Streak reward","Food Streak");
            RegisterPopup(foodReceipt,foodReceiptBody);
            if (Resources.Load<TextAsset>("Flow/Events/StreakFxfx_appear") != null)
            {
                var fxRect = NewRect("Streak FX", foodReceiptBody);
                Place(fxRect, .10f, .50f, .90f, .92f);
                foodReceiptFx = fxRect.gameObject.AddComponent<FlowSpinMesh>();
            }
            FoodPicture(foodReceiptBody,"Cookie",foodCookie,.35f,.608f,.65f,.818f);
            if (Resources.Load<TextAsset>("Flow/Events/StreakFlag1change_full") != null)
            {
                var flagRect = NewRect("Streak flag", foodReceiptBody);
                Place(flagRect, .66f, .62f, .86f, .82f);
                foodReceiptFlag = flagRect.gameObject.AddComponent<FlowSpinMesh>();
            }
            foodReceiptScore = ProfileText(foodReceiptBody,"Points","",.08f,.543f,.92f,.614f,31);
            foodReceiptTitle = ProfileText(foodReceiptBody,"Milestone","",.075f,.459f,.925f,.55f,32);
            foodReceiptItems = AddImageBox(foodReceiptBody,"Rewards",.1f,.232f,.9f,.448f,FromHex("FFF2C9"));
            AddHomeControl(foodReceiptBody,"Continue Food Streak",null,"Continue",.22f,.082f,.78f,.21f,HomeTone.Lime,() =>
            {
                foodReceipt.gameObject.SetActive(false);
                popupBodies[outcomeOverlay].gameObject.SetActive(true);
                PlayPopup(outcomeOverlay);
            });
            foodReceipt.gameObject.SetActive(false);
        }

        private void PrepareFoodReceipt()
        {
            bool earned = game.FoodEarned>0;
            foodWinLabel.gameObject.SetActive(earned);
            Place(victoryLevel.rectTransform,.1f,.75f,earned ? .5f : .9f,.84f);
            foodWinAmount.text = $"+{game.FoodEarned}  (×{game.FoodWinFactor})";
            foodReceiptDue = game.FoodRewardEnd > game.FoodFirstReward;
            if (earned && !foodReceiptDue) game.CompleteFoodStreakPresentation();
            heldFoodGold = game.FoodWinGold;
            foodReceipt.gameObject.SetActive(false);
        }

        private bool ShowFoodReceipt()
        {
            if (foodReceipt.gameObject.activeSelf) return true;
            if (!foodReceiptDue || pendingGold>0 || victoryTime<pileUntil) return false;
            foodReceiptDue = false;
            game.CompleteFoodStreakPresentation();
            popupBodies[outcomeOverlay].gameObject.SetActive(false);
            foodReceipt.gameObject.SetActive(true);
            foodReceiptFx?.Clip("Flow/Events/StreakFx", "fx_appear", 1129f, repeat: false, after: "fx_interact");
            foodReceiptFlag?.Clip("Flow/Events/StreakFlag", "1change_full", 120f, repeat: false, after: "active");
            foodReceiptScore.text = $"+{CookieCount(game.FoodEarned)}   (×{game.FoodWinFactor} streak)";
            int first = game.FoodFirstReward, end = game.FoodRewardEnd;
            foodReceiptTitle.text = end == first+1 ? $"Milestone {end} reached!" : $"Milestones {first+1} - {end} reached!";
            foreach (Transform child in foodReceiptItems) UnityEngine.Object.Destroy(child.gameObject);
            var prizes = new List<FlowGame.Prize>();
            for (int i=first; i<end; i++) prizes.AddRange(FlowGame.FoodMilestones[i].Rewards);
            for (int i=0; i<prizes.Count; i++)
            {
                float x = i/(float)prizes.Count, right = (i+1)/(float)prizes.Count;
                FoodPicture(foodReceiptItems,"Prize",FoodPrizeIcon(prizes[i].Type),x,.345f,right,.96f);
                ProfileText(foodReceiptItems,"Amount",prizes[i].ToString(),x+.012f,.025f,right-.012f,.34f,28);
            }
            game.Audio.Play(FlowAudio.Cue.Unlock);
            PlayPopup(foodReceipt);
            int gold = heldFoodGold;
            heldFoodGold = 0;
            FlyGold(foodReceiptItems,gold,delay:.35f);
            return true;
        }

        // Mirrors FoodStreakProgressStep.Run (RID 13371): presents unshown Food Streak score/reward on Home entry.
        internal void PresentPendingFoodStreakOnHome()
        {
            if (!game.HasPendingFoodStreakPresentation) return;
            game.CompleteFoodStreakPresentation();
            OpenFoodStreak();
        }
    }
}
