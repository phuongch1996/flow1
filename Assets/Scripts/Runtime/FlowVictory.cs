using System;
using UnityEngine;
using UnityEngine.UI;

namespace FLow
{
    public sealed partial class FlowGame
    {
        internal bool WinBoosted { get; private set; }

        internal void DoubleWinReward(Action<int> finished)
        {
            if (!WinAdUnlocked || !playing || !completed || !success || WinBoosted || speedAdPending || WinGoldGranted <= 0) return;
            RequestRewardedAd(error =>
            {
                if (error != null) { finished(0); return; }
                WinBoosted = true;
                int bonus = Math.Min(int.MaxValue - gold, WinGoldGranted);
                SetGold(gold + bonus);
                PlayerPrefs.Save();
                finished(bonus);
            }, provider: RewardVideoProvider(), expectedSuccess: true);
        }
    }

    public sealed partial class FlowUI
    {
        private RawImage victoryPicture;
        private Text victoryLevel, victoryAmount, victoryHint;
        Image wonCard;
        Text wonCardBonus;
        private RectTransform victoryPile;
        private Button victoryClose, victoryNext, victoryAd;
        private CanvasGroup nextGroup, adGroup;
        private float victoryTime, rewardTime, pileUntil;
        private const float CoinHold = .65f;
        private const int Rays = 12;
        private readonly Image[] sparks = new Image[4 * Rays];

        private void BuildVictory()
        {
            var area = NewRect("Victory bounds", outcomeOverlay);
            Place(area, .074f, .105f, .926f, .878f);
            var panel = RewardFrame(area, "Outcome Panel", "Level Complete!");
            panel.GetComponent<AspectRatioFitter>().aspectRatio = 492f / 676f;
            RegisterPopup(outcomeOverlay, panel);
            victoryLevel = AddText(panel, "Level number", "", 35, FontStyle.Bold, titleColor, TextAnchor.MiddleCenter);
            Place(victoryLevel.rectTransform, .1f, .75f, .9f, .84f);

            var frame = AddToyPanel(panel, "Completed artwork", .246f, .369f, .754f, .739f,
                FromHex("FFF7E7"), FromHex("DBAA73"));
            var surface = AddImageBox(frame, "Picture", .035f, .035f, .965f, .965f, boardSurface);
            var picture = NewRect("Original pixel art", surface);
            victoryPicture = picture.gameObject.AddComponent<RawImage>();
            victoryPicture.raycastTarget = false;
            picture.gameObject.AddComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.FitInParent;

            wonCard=AddImage(panel,"Album card",Color.white,false);
            wonCard.preserveAspect=true;
            Place(wonCard.rectTransform,.767f,.47f,.97f,.68f);
            wonCardBonus=ProfileText(panel,"Card bonus","",.76f,.406f,.98f,.477f,18);
            victoryPile = NewRect("Win reward", panel);
            Place(victoryPile, .31f, .117f, .69f, .277f);
            var coins = AddImage(victoryPile, "Coins", Color.white, false);
            coins.sprite = LoadFlowSprite("Victorycoins");
            coins.preserveAspect = true;
            Place(coins.rectTransform, 0, .09f, .48f, .91f);
            victoryAmount = AddText(victoryPile, "Amount", "", 47, FontStyle.Bold, titleColor, TextAnchor.MiddleCenter);
            Place(victoryAmount.rectTransform, .48f, 0, 1, 1);

            Button ActionButton(string name, string art, string caption, float left, float bottom, float height, Action onTap)
            {
                var face = AddImage(panel, name, Color.white, false);
                face.sprite = LoadFlowSprite("Victory" + art);
                Place(face.rectTransform, left, bottom, 1 - left, bottom + height);
                var label = AddText(face.transform, "Caption", caption, 30, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
                Place(label.rectTransform, art == "play" ? .25f : .04f, .12f, .95f, .96f);
                label.resizeTextForBestFit = true;
                label.resizeTextMaxSize = 30;
                var stroke = label.gameObject.AddComponent<Outline>();
                stroke.effectColor = FromHex(art == "play" ? "336916" : "9F4610");
                stroke.effectDistance = new Vector2(2, -2);
                var button = AddPressButton(face, onTap);
                button.transition = Selectable.Transition.None;
                return button;
            }

            victoryAd = ActionButton("Double win coins", "play", "×2 Coins", .228f, .202f, .127f, WatchWinAd);
            adGroup = victoryAd.gameObject.AddComponent<CanvasGroup>();
            var video = AddImage(victoryAd.transform, "Watch video", Color.white, false);
            video.sprite = LoadFlowSprite("Victoryvideo");
            video.preserveAspect = true;
            Place(video.rectTransform, .075f, .24f, .26f, .85f);
            victoryHint = AddText(panel, "Ad status", "", 18, FontStyle.Bold, titleColor, TextAnchor.MiddleCenter);
            Place(victoryHint.rectTransform, .06f, .171f, .94f, .211f);
            victoryNext = ActionButton("Button NEXT LEVEL", "orange", "Next Level", .26f, .068f, .11f, game.NextLevel);
            nextGroup = victoryNext.gameObject.AddComponent<CanvasGroup>();
            victoryClose = AddIconButton(panel, "Close victory", closeIcon, .852f, .807f, 1, .953f, RequestHome);
            BuildFoodReceipt(panel);

            for (int i = 0; i < sparks.Length; i++)
            {
                var spark = AddImage(panel, "Firework", Color.white, false);
                spark.sprite = roundButton;
                spark.raycastTarget = false;
                sparks[i] = spark;
            }
        }

        // Sample the original tile faces before pickups change the board.
        private void CaptureVictoryPicture()
        {
            if (victoryPicture.texture != null) UnityEngine.Object.Destroy(victoryPicture.texture);
            int w = board.Width, h = board.Height;
            var picture = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var pixels = new Color32[w * h];
            var source = boardTexture.GetPixelData<Color32>(0);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    pixels[y * w + x] = source[(TileShadowDepth + y * TilePixels + TilePixels / 2) *
                        boardTexture.width + x * TilePixels + TilePixels / 2];
            picture.SetPixels32(pixels);
            picture.Apply(false, true);
            victoryPicture.texture = picture;
            victoryPicture.GetComponent<AspectRatioFitter>().aspectRatio = (float)w / h;
        }

        private void RefreshVictory()
        {
            bool show = game.IsCompleted && game.IsSuccess && !IsSlimeAnimating;
            if (show == outcomeOverlay.gameObject.activeSelf) return;
            outcomeOverlay.gameObject.SetActive(show);
            MoveGameGold(show ? winGoldSlot : gameGoldSlot);
            if (!show) return;
            popupBodies[outcomeOverlay].gameObject.SetActive(true);
            victoryLevel.text = "Level " + game.LevelNumber;
            bool hasCard=game.VictoryCard>=0;
            wonCard.gameObject.SetActive(hasCard);
            wonCardBonus.gameObject.SetActive(hasCard);
            if(hasCard)
            {
                wonCard.sprite=EventSprite("Card"+(game.VictoryCard+1));
                wonCardBonus.text=game.VictoryTickets>0 ? "+"+game.VictoryTickets+" tickets" : "NEW";
            }
            PrepareFoodReceipt();
            victoryTime = 0;
            game.Audio.Play(FlowAudio.Cue.Win);
            BeginVictoryFlight(game.WinGoldGranted);
            PlayPopup(outcomeOverlay);
        }

        private bool OfferDouble => game.WinAdUnlocked && !game.WinBoosted && game.WinGoldGranted > 0 && game.Gold < int.MaxValue;

        private void BeginVictoryFlight(int amount)
        {
            victoryHint.text = "";
            victoryAmount.text = amount.ToString();
            victoryPile.gameObject.SetActive(amount > 0);
            rewardTime = 0;
            pileUntil = victoryTime + CoinHold;
            float bottom = OfferDouble ? .068f : .138f;
            Place((RectTransform)victoryNext.transform, .26f, bottom, .74f, bottom + .105f);
            FlyGold(victoryPile, amount, delay: CoinHold - .09f);
            TickVictory(0);
        }

        private void WatchWinAd()
        {
            if (!OfferDouble || game.IsSpeedAdPending || !victoryAd.interactable) return;
            victoryHint.text = "Opening video...";
            game.DoubleWinReward(bonus =>
            {
                if (bonus > 0) BeginVictoryFlight(bonus);
                else victoryHint.text = "Video incomplete or unavailable";
            });
            TickVictory(0);
        }

        private void TickVictory(float dt)
        {
            victoryTime += dt;
            TickFireworks();
            if (victoryTime >= pileUntil) victoryPile.gameObject.SetActive(false);
            if (ShowFoodReceipt()) return;
            if (game.DailyUnlockDue && pendingGold == 0)
            {
                if (!dailyUnlockArea.parent.gameObject.activeSelf)
                {
                    popupBodies[outcomeOverlay].gameObject.SetActive(false);
                    game.Audio.Play(FlowAudio.Cue.Unlock);
                    OpenFeature(dailyUnlockArea);
                }
                return;
            }
            if (pendingGold > 0) rewardTime = 0;
            else rewardTime += dt;
            bool offer = OfferDouble;
            AnimateAction(victoryAd, adGroup, offer ? rewardTime : 0);
            AnimateAction(victoryNext, nextGroup, rewardTime - (offer ? .24f : 0f));
            victoryClose.gameObject.SetActive(game.HomeUnlocked && victoryNext.interactable);
        }

        private void AnimateAction(Button button, CanvasGroup group, float elapsed)
        {
            float t = Mathf.Clamp01(elapsed / .22f);
            button.gameObject.SetActive(t > 0);
            button.interactable = t >= 1 && !game.IsSpeedAdPending;
            group.alpha = t;
            group.transform.localScale = Vector3.one * (t < .65f
                ? Mathf.SmoothStep(.82f, 1.06f, t / .65f)
                : Mathf.SmoothStep(1.06f, 1, (t - .65f) / .35f));
        }

        private void TickFireworks()
        {
            if (victoryTime > 1.6f && !sparks[sparks.Length - 1].gameObject.activeSelf) return;
            Burst(0, .09f, .97f, .10f, new Color32(255, 202, 69, 255));
            Burst(1, .90f, 1.02f, .28f, new Color32(100, 223, 255, 255));
            Burst(2, .03f, .43f, .53f, new Color32(255, 121, 162, 255));
            Burst(3, .97f, .30f, .72f, new Color32(176, 240, 114, 255));
        }

        private void Burst(int index, float x, float y, float delay, Color color)
        {
            float t = (victoryTime - delay) / .74f;
            for (int i = 0; i < Rays; i++)
            {
                var spark = sparks[index * Rays + i];
                spark.gameObject.SetActive(t >= 0 && t < 1);
                if (!spark.gameObject.activeSelf) continue;
                float angle = i * 360f / Rays + index * 17f;
                var rect = spark.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(x, y);
                rect.localRotation = Quaternion.Euler(0, 0, angle);
                rect.sizeDelta = new Vector2(6, 21) * (1 - t * .75f);
                float radius = (1 - (1 - t) * (1 - t)) * (i % 2 == 0 ? 108 : 78);
                rect.anchoredPosition = (Vector2)(rect.localRotation * Vector3.up) * radius + Vector2.down * (t * t * 47);
                color.a = 1 - t * t;
                spark.color = color;
            }
        }
    }
}
