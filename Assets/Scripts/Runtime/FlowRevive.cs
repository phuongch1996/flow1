using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FLow
{
    public sealed partial class FlowGame
    {
        private const int DailyReviveAds = 3;
        private const string ReviveAdDayKey = "FLow.Revive.AdDay";
        private const string ReviveAdCountKey = "FLow.Revive.AdCount";
        private readonly System.Random reviveRandom = new System.Random();
        private int reviveCount;
        private bool usedReviveAd, lossSettled;
        internal bool HeartLost { get; private set; }
        internal int RevivePrice => reviveCount == 0 ? 900 : 1900;
        internal int ReviveBoxCount => reviveCount == 0 ? Math.Min(3, OccupiedTraySlots) : OccupiedTraySlots;
        internal int ReviveAdsLeft => PlayerPrefs.GetInt(ReviveAdDayKey) == LocalCalendarDate
            ? Mathf.Clamp(DailyReviveAds - PlayerPrefs.GetInt(ReviveAdCountKey), 0, DailyReviveAds)
            : DailyReviveAds;
        internal bool CanRevive => playing && completed && !success && !loading && !lossSettled && ReviveBoxCount > 0;
        internal bool CanWatchRevive => CanRevive && gold < RevivePrice && !usedReviveAd && ReviveAdsLeft > 0;

        private void ShowFailure()
        {
            completed = true;
            success = false;
            if (ReviveBoxCount == 0) SettleLoss();
            else ui.UpdateAll();
        }

        internal void SettleLoss()
        {
            if (!playing || !completed || success || lossSettled || speedAdPending) return;
            lossSettled = true;
            EndAttempt(false);
            BreakFoodStreak();
            long now = UtcSeconds;
            HeartLost = levelNumber >= FirstHeartLevel && InfiniteSeconds == 0 && HeartCount(now) > 0;
            if (HeartLost) SetHeartDeadline(now + MissingHeartSeconds(now) + HeartInterval);
            ui.UpdateAll();
        }

        internal void Revive(bool watchAd, Action<string> feedback)
        {
            if (!CanRevive || speedAdPending) return;
            if (!watchAd)
            {
                if (gold < RevivePrice) { feedback("Not enough gold"); return; }
                SetGold(gold - RevivePrice);
                ResumeFromLoss();
                return;
            }

            if (!CanWatchRevive) { feedback("No ad revive available"); return; }
            var provider = RewardVideoProvider();
            if (provider == null) { feedback("Reward ad unavailable"); return; }
            RequestRewardedAd(error =>
            {
                if (error != null) { feedback(error); return; }
                if (!CanRevive) return;
                int used = DailyReviveAds - ReviveAdsLeft;
                PlayerPrefs.SetInt(ReviveAdDayKey, LocalCalendarDate);
                PlayerPrefs.SetInt(ReviveAdCountKey, used + 1);
                usedReviveAd = true;
                ResumeFromLoss();
            }, provider: provider, expectedSuccess: false);
        }

        private void ResumeFromLoss()
        {
            int count = ReviveBoxCount;
            int keys = board.KeysObtained;
            reviveCount++;
            completed = false;
            message = "";
            PlayerPrefs.Save();
            // Loss is evaluated only after all couriers have finished. Empty
            // pieces leave via the same animation and compaction as normal play.
            foreach (var piece in tray)
            {
                if (piece.UnitsLeft <= 0) continue;
                removedCount += board.ClearForRevive(piece, reviveRandom);
                piece.UnitsLeft = 0;
                if (--count == 0) break;
            }
            Audio.Play(FlowAudio.Cue.Booster);
            if (board.KeysObtained > keys) ui.AnimateUnlockedBlocks(keys);
            ui.RedrawBoardPixels();
            if (board.Remaining == 0) FinishWin();
            else ui.UpdateAll();
        }
    }

    public sealed partial class FlowUI
    {
        private RectTransform failureOverlay, failureGoldSlot, failurePage, revivePage, revivePreview;
        private Text failureLevel, failureCost, reviveTitle, reviveStatus, reviveCaption, revivePrice, reviveAdLabel;
        private Button reviveGoldButton, reviveAdButton, failureHome;
        private RectTransform reviveFailOfferBar;
        private Image reviveFailOfferArt;
        private Text reviveFailOfferText;
        private Button reviveFailOfferBtn;
        private int reviveOfferMode; // 0=FailOffer, 1=Starter, 2=NoAds, 3=BattlePass
        private RectTransform streakFailConfirmPage;
        private Text streakFailConfirmBody;
        private FlowSpinMesh streakFailConfirmSpine;
        private readonly List<Image> reviveBoxes = new List<Image>();

        private void BuildRevive()
        {
            failureOverlay = NewRect("Loss overlay",gameScreen);
            Stretch(failureOverlay);
            var dim = AddImage(failureOverlay,"Shade",new Color(.14f,.07f,.1f,.7f),false);
            Place(dim.rectTransform,-1,-1,2,2);
            dim.raycastTarget = true;
            failureGoldSlot = PopupGoldSlot(failureOverlay,gameGoldSlot);

            RectTransform Page(string title, Action close)
            {
                var area = NewRect(title+" area",failureOverlay);
                Place(area,.12f,.12f,.88f,.88f);
                var frame = RewardFrame(area,title,title);
                AddIconButton(frame,"Close "+title,closeIcon,419f/492f,1f-124f/644f,1f,1f-30f/644f,close);
                return frame;
            }

            failurePage = Page("Level Failed",game.ReturnHome);
            failureLevel = SpeedCaption(failurePage,"",34,.08f,.715f,.92f,.81f);
            BoosterArt(failurePage,"LeaveHeart",.34f,.472f,.66f,.715f);
            failureCost = SpeedCaption(failurePage,"",26,.08f,.39f,.92f,.475f);
            AddHomeControl(failurePage,"Retry level",null,"Try Again",
                .20f,.258f,.80f,.385f,HomeTone.Lime,game.Restart);
            failureHome = AddHomeControl(failurePage,"Failure home",null,"Home",
                .20f,.115f,.80f,.242f,HomeTone.Blue,game.ReturnHome);

            revivePage = Page("Revive", RequestDeclineRevive);
            reviveTitle = revivePage.Find("Title").GetComponent<Text>();
            reviveCaption = SpeedCaption(revivePage,"",30,.08f,.695f,.92f,.8f);
            revivePreview = NewRect("Blocks to clear",revivePage);
            Place(revivePreview,.105f,.536f,.895f,.69f);
            reviveStatus = SpeedCaption(revivePage,"",23,.075f,.438f,.925f,.527f);
            reviveGoldButton = AddHomeControl(revivePage,"Revive with gold",null,"Revive",
                .145f,.305f,.855f,.433f,HomeTone.Lime,()=>RequestRevive(false));
            revivePrice = reviveGoldButton.GetComponentInChildren<Text>();
            Place(revivePrice.rectTransform,.22f,.15f,.92f,.94f);
            AddIcon(reviveGoldButton.transform,"coin",.095f,.19f,.25f,.88f);
            reviveAdButton = AddHomeControl(revivePage,"Revive with ad",null,"Watch Ad",
                .145f,.15f,.855f,.278f,HomeTone.Orange,()=>RequestRevive(true));
            reviveAdLabel = reviveAdButton.GetComponentInChildren<Text>();
            Place(reviveAdLabel.rectTransform,.20f,.15f,.93f,.94f);
            AddIcon(reviveAdButton.transform,"play",.09f,.13f,.28f,.91f).color = Color.white;

            // Exact 0.68 GameOutOfTime.CheckActiveFailOffer (RID 10654): FailOffer -> StarterPack -> NoAds -> BattlePass.
            reviveFailOfferBar = AddImageBox(revivePage, "FailOfferBanner", .06f, .025f, .94f, .135f, FromHex("FFF3C4"));
            reviveFailOfferArt = AddImage(reviveFailOfferBar, "OfferArt", Color.white, false);
            reviveFailOfferArt.preserveAspect = true;
            Place(reviveFailOfferArt.rectTransform, .015f, .08f, .18f, .92f);
            reviveFailOfferText = ProfileText(reviveFailOfferBar, "FailOfferInfo", "", .19f, .06f, .70f, .94f, 14, TextAnchor.MiddleLeft);
            reviveFailOfferBtn = AddHomeControl(reviveFailOfferBar, "Buy Fail Offer", null, "$4.99",
                .71f, .14f, .98f, .86f, HomeTone.Blue, () =>
                {
                    bool bought = reviveOfferMode switch
                    {
                        0 => game.PreviewFailOffer(),
                        1 => game.PreviewOffer(0, 0),
                        2 => game.PreviewOffer(1, 0),
                        3 => game.ActivatePremiumPassPreview(),
                        _ => false
                    };
                    if (bought)
                    {
                        game.Audio.EventSound("ui_ShowReward");
                        RefreshGold();
                        ShowReviveOffer();
                    }
                });
            reviveFailOfferBar.gameObject.SetActive(false);

            // FoodStreakFailedConfirm (RID 10624-10634): warns with FoodStreak_AreYouSure Spine before losing active streak.
            streakFailConfirmPage = Page("Lose Streak?", () => { streakFailConfirmPage.gameObject.SetActive(false); revivePage.gameObject.SetActive(true); });
            if (Resources.Load<TextAsset>("Flow/Events/StreakWarnx5") != null)
            {
                var warnRect = NewRect("FoodStreakFailedConfirm Spine", streakFailConfirmPage);
                Place(warnRect, .18f, .50f, .82f, .82f);
                streakFailConfirmSpine = warnRect.gameObject.AddComponent<FlowSpinMesh>();
            }
            streakFailConfirmBody = SpeedCaption(streakFailConfirmPage, "", 25, .08f, .37f, .92f, .50f);
            AddHomeControl(streakFailConfirmPage, "Keep streak", null, "Keep Streak",
                .18f, .245f, .82f, .365f, HomeTone.Lime, () =>
                {
                    streakFailConfirmPage.gameObject.SetActive(false);
                    revivePage.gameObject.SetActive(true);
                });
            AddHomeControl(streakFailConfirmPage, "Give up streak", null, "Give Up",
                .18f, .105f, .82f, .225f, HomeTone.Orange, () =>
                {
                    streakFailConfirmPage.gameObject.SetActive(false);
                    game.SettleLoss();
                });
            streakFailConfirmPage.gameObject.SetActive(false);

            failureOverlay.gameObject.SetActive(false);
        }

        private void RequestDeclineRevive()=>ConfirmEventExit(DeclineAfterRush,DeclineAfterRush);

        private void DeclineAfterRush()
        {
            string warnClip = game.LeavingBreaksStreak ? game.FoodStreakWarnClip : null;
            if (streakFailConfirmPage != null && warnClip != null)
            {
                revivePage.gameObject.SetActive(false);
                streakFailConfirmPage.gameObject.SetActive(true);
                streakFailConfirmBody.text = $"You will lose your ×{game.FoodFactor} cookie streak!";
                streakFailConfirmSpine?.Clip("Flow/Events/StreakWarn", warnClip, 520f);
                return;
            }
            game.SettleLoss();
        }

        private void RequestRevive(bool ad)
        {
            if (game.IsSpeedAdPending || !game.CanRevive) return;
            reviveStatus.text = ad ? "Opening video..." : "";
            var group = revivePage.GetComponent<CanvasGroup>();
            if (ad) group.interactable = false;
            game.Revive(ad, error =>
            {
                reviveStatus.color = FromHex("952D11");
                reviveStatus.text = error;
                group.interactable = true;
            });
        }

        private void ShowReviveOffer()
        {
            int count = game.ReviveBoxCount;
            reviveTitle.text = game.OccupiedTraySlots >= game.TrayCapacity ? "Out of Space" : "No Moves Left";
            reviveCaption.text = count == game.OccupiedTraySlots ? "Clear the entire tray" : "Clear the first " + count + " blocks";
            reviveStatus.color = FromHex("643319");
            reviveStatus.text = game.LeavingBreaksStreak ? $"Revive to keep your ×{game.FoodFactor} cookie streak!" :
                "Clear matching pixels and keep playing";
            if(game.ClimbLoss>0)reviveStatus.text="Revive to keep "+game.ClimbLoss+" climb pts"+(game.LeavingBreaksStreak?" and your streak!":"!");
            revivePrice.text = "Revive   " + game.RevivePrice;
            bool ad = game.CanWatchRevive;
            reviveAdButton.gameObject.SetActive(ad);
            reviveAdLabel.text = "Watch Ad (" + game.ReviveAdsLeft + " left)";
            float y = ad ? .305f : .245f;
            Place((RectTransform)reviveGoldButton.transform,.145f,y,.855f,y+.128f);

            // Mirrors GameOutOfTime.CheckActiveFailOffer (RID 10654): FailOffer (0..4) -> Starter -> NoAds -> BattlePass.
            if (reviveFailOfferBar != null)
            {
                long now = FlowGame.EventNow;
                var failPack = game.TestMode ? game.CurrentFailOffer : null;
                if (failPack != null)
                {
                    reviveOfferMode = 0;
                    reviveFailOfferBar.gameObject.SetActive(true);
                    var sp = EventSprite(failPack.ArtKey) ?? EventSprite("ShopFailOffer");
                    if (reviveFailOfferArt != null) { reviveFailOfferArt.sprite = sp; reviveFailOfferArt.enabled = sp != null; }
                    reviveFailOfferText.text = $"{failPack.Name}\n{failPack.Summary}";
                    reviveFailOfferBtn.GetComponentInChildren<Text>().text = failPack.Price;
                }
                else if (game.TestMode && game.HasReviveStarterOffer(now))
                {
                    reviveOfferMode = 1;
                    reviveFailOfferBar.gameObject.SetActive(true);
                    var sp = EventSprite("OfferStarterBanner") ?? EventSprite("Starter");
                    if (reviveFailOfferArt != null) { reviveFailOfferArt.sprite = sp; reviveFailOfferArt.enabled = sp != null; }
                    reviveFailOfferText.text = $"Starter Pack (was $9.4)\n{FlowGame.OfferPackLabel(0, 0)}";
                    reviveFailOfferBtn.GetComponentInChildren<Text>().text = "$1.99";
                }
                else if (game.TestMode && game.HasReviveNoAdsOffer(now))
                {
                    reviveOfferMode = 2;
                    reviveFailOfferBar.gameObject.SetActive(true);
                    var sp = EventSprite("OfferNoAdsBanner") ?? EventSprite("NoAds");
                    if (reviveFailOfferArt != null) { reviveFailOfferArt.sprite = sp; reviveFailOfferArt.enabled = sp != null; }
                    reviveFailOfferText.text = $"No Ads Pack (was $22)\n{FlowGame.OfferPackLabel(1, 0)}";
                    reviveFailOfferBtn.GetComponentInChildren<Text>().text = "$9.99";
                }
                else if (game.TestMode && game.HasReviveBattlePassOffer)
                {
                    reviveOfferMode = 3;
                    reviveFailOfferBar.gameObject.SetActive(true);
                    var sp = EventSprite("ShopFailOffer");
                    if (reviveFailOfferArt != null) { reviveFailOfferArt.sprite = sp; reviveFailOfferArt.enabled = sp != null; }
                    reviveFailOfferText.text = "Food Pass Premium\nUnlock Premium track + Max Hearts +3";
                    reviveFailOfferBtn.GetComponentInChildren<Text>().text = "$9.99";
                }
                else
                {
                    reviveOfferMode = -1;
                    reviveFailOfferBar.gameObject.SetActive(false);
                }
            }

            float width = Mathf.Min(.253f,1f/count);
            int i = 0;
            foreach (var piece in game.Tray)
            {
                if (piece.UnitsLeft <= 0) continue;
                if (reviveBoxes.Count == i)
                {
                    var image = BoosterArt(revivePreview,"QueueBox",0,0,1,1);
                    AddBoxNumber(image.transform,"Remaining pixels");
                    reviveBoxes.Add(image);
                }
                var box = reviveBoxes[i];
                box.gameObject.SetActive(true);
                float left = .5f + (i-count*.5f)*width;
                Place(box.rectTransform,left+.008f,0,left+width-.008f,1);
                box.color = PieceColour(piece);
                box.GetComponentInChildren<Text>().text = piece.UnitsLeft.ToString();
                if (++i == count) break;
            }
            for (;i<reviveBoxes.Count;i++) reviveBoxes[i].gameObject.SetActive(false);
        }

        private void RefreshFailure()
        {
            bool visible = game.IsCompleted && !game.IsSuccess && !IsSlimeAnimating;
            if (!visible)
            {
                if (failureOverlay.gameObject.activeSelf)
                {
                    failureOverlay.gameObject.SetActive(false);
                    if (streakFailConfirmPage != null) streakFailConfirmPage.gameObject.SetActive(false);
                    if (revivePage.TryGetComponent<CanvasGroup>(out var group)) group.interactable = true;
                }
                if (gameGold.transform.parent.parent == failureGoldSlot)
                MoveGameGold(gameGoldSlot);
                return;
            }
            bool offer = game.CanRevive;
            bool opening = !failureOverlay.gameObject.activeSelf;
            if (!opening && offer && streakFailConfirmPage.gameObject.activeSelf)return;
            if (!opening && revivePage.gameObject.activeSelf == offer) return;
            failureOverlay.gameObject.SetActive(true);
            if (opening)
            {
            MoveGameGold(failureGoldSlot);
                game.Audio.Play(FlowAudio.Cue.Lose);
            }
            failurePage.gameObject.SetActive(!offer);
            revivePage.gameObject.SetActive(offer);
            if (offer) ShowReviveOffer();
            else
            {
                failureLevel.text = "Level " + game.LevelNumber;
                failureHome.gameObject.SetActive(game.HomeUnlocked);
                failurePage.Find("Close Level Failed").gameObject.SetActive(game.HomeUnlocked);
                failureCost.text = game.HeartLost ? "-1 Heart" : "No heart lost";
            }
            var page = offer ? revivePage : failurePage;
            RegisterPopup(failureOverlay,page);
            PlayPopup(failureOverlay);
            page.GetComponent<CanvasGroup>().interactable = true;
        }
    }
}
