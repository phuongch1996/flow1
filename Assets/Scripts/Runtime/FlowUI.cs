using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FLow
{
    // Generated uGUI: no purchased sprites, fonts, prefabs or assets are required.
    // Screen-space layout is a portrait prototype, with a responsive canvas scaler.
    public sealed class FlowUI
    {
        private readonly FlowGame game;
        private readonly Font font;
        private readonly Sprite rounded;
        private readonly RectTransform root;
        private readonly RectTransform contentArea;
        private Rect previousViewport;
        private readonly Text levelText;
        private readonly RectTransform home;
        private readonly RectTransform gameScreen;
        private readonly CanvasGroup homeCanvas;
        private readonly CanvasGroup gameCanvas;
        private const float ScreenTransitionDuration = .30f;
        private CanvasGroup visibleScreen;
        private CanvasGroup outgoingScreen;
        private float screenTransitionTime;

        public bool IsScreenTransitioning => outgoingScreen != null;
        private readonly RectTransform pauseOverlay;
        private readonly List<RectTransform> featurePanels = new List<RectTransform>();
        private readonly Dictionary<string, Sprite> featureIcons = new Dictionary<string, Sprite>();
        private readonly InputField levelInput;
        private readonly Text homeLevel;
        private Text musicToggle;
        private Text effectsToggle;
        private readonly Text homeGold;
        private readonly Text gameGold;
        private Text buySpeed2;
        private int lastSpeedPurchaseState = int.MinValue;
        private readonly Text homeFeedback;
        private readonly Text speedLabel;
        private RectTransform speedMenu;
        private Text speedFeedback;
        private readonly Text[] speedOptions = new Text[3];
        private readonly Image[] speedAdIcons = new Image[3];
        private readonly Text trayKeyCount;
        private readonly RectTransform trayKeyBadge;
        private readonly RectTransform trayPanel;
        private readonly RectTransform queueContainer;
        private readonly RectTransform trayContainer;
        private readonly RawImage boardImage;
        private readonly AspectRatioFitter boardFrame;
        private readonly RectTransform keyMarkers;
        private readonly RectTransform cookieMarkers;
        private readonly List<(Text Label, int Threshold, bool Obstacle, bool RocketHits)> areaCounters =
            new List<(Text, int, bool, bool)>();
        private readonly List<(Text Label, BigBoardBlock Block)> bigCounters = new List<(Text, BigBoardBlock)>();
        private readonly RectTransform outcomeOverlay;
        private readonly Text outcomeTitle;
        private readonly Text outcomeDescription;
        private readonly Text outcomeAction;
        private readonly List<Image> queueImages = new List<Image>();
        private readonly List<Text> queueLabels = new List<Text>();
        private readonly List<Image> nextImages = new List<Image>();
        private readonly List<Text> nextLabels = new List<Text>();
        private readonly List<LockIcon> frontLocks = new List<LockIcon>();
        private readonly List<LockIcon> nextLocks = new List<LockIcon>();
        private readonly List<LockIcon> breakingLocks = new List<LockIcon>();
        private readonly List<Image> trayImages = new List<Image>();
        private readonly List<Text> trayTexts = new List<Text>();
        private readonly Dictionary<QueuePiece, TraySlime> slimes = new Dictionary<QueuePiece, TraySlime>();
        private readonly List<QueuePiece> retiredSlimes = new List<QueuePiece>();
        private readonly RectTransform slimeLayer;
        private readonly RectTransform slimeCave;
        private readonly RectTransform boardSlot;
        private readonly Canvas canvas;
        private const float CaveTop = .459f;
        private const float BoardCaveGapPixels = 10f;
        private const float BoardShadowDepth = 7f;
        private readonly List<Delivery> deliveries = new List<Delivery>();
        private readonly Stack<Delivery> availableRunners = new Stack<Delivery>();
        private FlowCourierRoutes courierRoutes;
        private const float PickupRunSpeed = 530f;
        private const float ReturnRunSpeed = 510f;
        private const float CaveHopDuration = .22f;
        private float animationTime;
        private const float CourierLaunchDuration = .17f;
        private const float HatchOpeningDuration = .045f;
        private const float HatchClosingDuration = .07f;
        private const float UfoDuration = .90f;
        private const float UfoSwapTime = .53f;
        private readonly List<(RectTransform Icon, RectTransform Card, CanvasGroup Block)> ufoFlights =
            new List<(RectTransform, RectTransform, CanvasGroup)>();
        private Action ufoSwap;
        private float ufoTime;
        public bool IsUfoAnimating => ufoFlights.Count > 0;
        private const float TrayShiftDuration = .27f;
        private const float TrayExitJumpDuration = .37f;
        private const float TrayExitDuration = .47f;
        private sealed class TraySlime
        {
            public QueuePiece Piece;
            public RectTransform Root;
            public Image Tile;
            public Text Count;
            public Button PickButton;
            public Outline PickOutline;
            public RectTransform Hatch;
            public RectTransform HatchLid;
            public float HatchUntil;
            public float HatchOpenAmount;
            public Vector2 From;
            public Vector2 Target;
            public float Arrival = 1;
            public float Exit;
            public Vector2 ExitFrom;
            public int Slot = -1;
            public float Shift = TrayShiftDuration;
            public Vector2 ShiftFrom;
            public bool HiddenInFlight;
        }

        private sealed class Delivery
        {
            public FlowSlimeView Runner;
            public Image Cargo;
            public bool IsRocket;
            public bool PickedUp;
            public PixelCell Cell;
            public Vector2 Start;
            public Vector2 LaunchLanding;
            public readonly List<(int X, int Y)> Path = new List<(int, int)>();
            public float Time;
        }
        private sealed class LockIcon
        {
            public RectTransform Root;
            public RectTransform Left;
            public RectTransform Right;
            public CanvasGroup Opacity;
            public float Age;
        }
        public bool IsSlimeAnimating
        {
            get
            {
                if (IsUfoAnimating || deliveries.Count > 0) return true;
                foreach (var slime in slimes.Values)
                    if (slime.Arrival < FlowGame.SlimeArrivalDuration ||
                        slime.Shift < TrayShiftDuration || slime.Piece.UnitsLeft <= 0) return true;
                return false;
            }
        }

        private Texture2D boardTexture;
        private FlowBoard board;
        private const int TilePixels = 6;
        private const float AdBannerHeightFraction = .11f;
        private static readonly string[] HiddenTileMark = { "0110", "1001", "0010", "0000", "0010" };
        private static readonly string[] KeyTileMark = { "0110", "1001", "0110", "0010", "0011" };
        private readonly Color background = FromHex("F3BE91");
        private readonly Color panel = FromHex("FFF5ED");
        private readonly Color card = FromHex("E5D6CE");
        private readonly Color titleColor = FromHex("30283A");
        private readonly Color secondary = FromHex("594557");
        private readonly Color accent = FromHex("653C89");
        private Color[] displayPalette;
        private readonly Color boardSurface = FromHex("E9D9CE");
        private readonly Color tileShadow = FromHex("674437");

        public bool IsPaused => pauseOverlay.gameObject.activeSelf ||
            (speedMenu != null && speedMenu.parent.gameObject.activeSelf);

        public FlowUI(FlowGame owner)
        {
            game = owner;
            font = GetFont();
            rounded = BuildRoundedSprite();
            var canvasGO = new GameObject("FLow UI - generated at runtime", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = canvasGO.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = canvasGO.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(720, 1280);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            root = (RectTransform)canvasGO.transform;
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;

            if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() == null)
            {
                var events = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                UnityEngine.Object.DontDestroyOnLoad(events);
            }
            UnityEngine.Object.DontDestroyOnLoad(canvasGO);

            var bg = new GameObject("Peach wood background", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            bg.transform.SetParent(root, false);
            bg.texture = BuildWoodBackground();
            bg.raycastTarget = false;
            Stretch(bg.rectTransform);
            contentArea = NewRect("Content above ad banner", root);

            home = NewRect("Home", contentArea);
            Stretch(home);
            homeCanvas = home.gameObject.AddComponent<CanvasGroup>();
            homeGold = AddGoldCounter(home);
            var homeTitle = AddText(home, "Game Title", "FLOW", 94, FontStyle.Bold, accent, TextAnchor.MiddleCenter);
            Place(homeTitle.rectTransform, .1f, .79f, .9f, .93f);
            var stage = AddImageBox(home, "Slime Stage", .11f, .49f, .89f, .775f, panel);
            var mint = new FlowSlimeView(stage, font, "Mint slime", false);
            Place(mint.Root, .09f, .13f, .61f, .92f);
            mint.SetColor(FromHex("37CA87"));
            var peach = new FlowSlimeView(stage, font, "Peach slime", false);
            Place(peach.Root, .56f, .12f, .93f, .69f);
            peach.SetColor(FromHex("FF8DA4"));
            homeLevel = AddText(home, "Saved Level", "", 32, FontStyle.Bold, titleColor, TextAnchor.MiddleCenter);
            Place(homeLevel.rectTransform, .14f, .408f, .86f, .47f);
            var play = AddButton(home, "PLAY", .17f, .303f, .83f, .389f, () => game.Restart(), FromHex("5DDB91"));
            play.fontSize = 34;
            play.resizeTextMaxSize = 34;
            Place(play.rectTransform, .32f, 0f, .82f, 1f);
            AddIcon(play.transform.parent, "play", .17f, .22f, .34f, .78f).color = play.color;
            var picker = AddImageBox(home, "Level Picker", .085f, .105f, .915f, .253f, panel);
            AddIconButton(picker, "Previous level", "left", .045f, .55f, .275f, .93f, () => BrowseLevel(-1));
            AddIconButton(picker, "Next level", "right", .30f, .55f, .53f, .93f, () => BrowseLevel(1));
            AddButton(picker, "+100,000 GOLD", .56f, .55f, .955f, .93f, () =>
            {
                game.GrantTestGold();
                homeGold.text = game.Gold.ToString();
            }, FromHex("FFC64C"));
            levelInput = AddLevelInput(picker);
            AddButton(picker, "GO", .68f, .075f, .955f, .465f, PlayEnteredLevel, FromHex("54DAA5"));
            homeFeedback = AddText(home, "Level Input Feedback", "", 20, FontStyle.Normal, secondary, TextAnchor.MiddleCenter);
            Place(homeFeedback.rectTransform, .08f, .254f, .92f, .3f);

            gameScreen = NewRect("In game", contentArea);
            Stretch(gameScreen);
            gameCanvas = gameScreen.gameObject.AddComponent<CanvasGroup>();
            levelText = AddText(gameScreen, "Level", "", 32, FontStyle.Bold, titleColor, TextAnchor.MiddleCenter);
            Place(levelText.rectTransform, .23f, .938f, .77f, .991f);
            speedLabel = AddButton(gameScreen, "1×", .825f, .946f, .956f, .984f, OpenSpeedMenu, FromHex("158CC8"));
            speedLabel.fontSize = 20;
            speedLabel.resizeTextMaxSize = 20;
            Place(speedLabel.rectTransform, .47f, 0, .94f, 1);
            AddIcon(speedLabel.transform.parent, "speed", .08f, .18f, .47f, .82f).color = speedLabel.color;
            gameGold = AddGoldCounter(gameScreen, compact: true);
            Place(levelText.rectTransform, .23f, .938f, .57f, .991f);
            AddIconButton(gameScreen, "Settings", "gear", .044f, .941f, .21f, .989f, () => SetPaused(true));

            boardSlot = NewRect("Pixel art area", gameScreen);
            Place(boardSlot, .035f, CaveTop, .965f, .889f);
            var boardPanel = AddImageBox(boardSlot, "Pixel Art Board", 0f, 0f, 1f, 1f, panel);
            var frameShadow = boardPanel.gameObject.AddComponent<Shadow>();
            frameShadow.effectColor = new Color(.40f, .25f, .13f, .40f);
            frameShadow.effectDistance = new Vector2(0f, -BoardShadowDepth);
            boardFrame = boardPanel.gameObject.AddComponent<AspectRatioFitter>();
            boardFrame.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            boardImage = new GameObject("Generated Pixel Art", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            boardImage.transform.SetParent(boardPanel, false);
            var pictureShadow = boardImage.gameObject.AddComponent<Shadow>();
            pictureShadow.effectColor = new Color(.47f, .31f, .19f, .30f);
            pictureShadow.effectDistance = new Vector2(1f, -2f);
            boardImage.color = Color.white;
            boardImage.raycastTarget = false;
            cookieMarkers = NewRect("Cookie counters", boardImage.transform);
            Stretch(cookieMarkers);
            keyMarkers = NewRect("Key markers", boardImage.transform);
            Stretch(keyMarkers);


            var queuePanel = NewRect("Queue", gameScreen);
            Place(queuePanel, .035f, .084f, .965f, .306f);
            queueContainer = NewRect("Queue Columns", queuePanel);
            Place(queueContainer, .035f, .055f, .965f, .95f);

            trayPanel = NewRect("Tray", gameScreen);
            Place(trayPanel, .035f, .318f, .965f, .403f);
            trayKeyBadge = AddImageBox(trayPanel, "Collected keys badge", .79f, .77f, .98f, .99f, card);
            AddIcon(trayKeyBadge, "key", .06f, .05f, .36f, .95f);
            trayKeyCount = AddText(trayKeyBadge, "Collected keys", "", 16, FontStyle.Bold, titleColor, TextAnchor.MiddleCenter);
            Place(trayKeyCount.rectTransform, .36f, 0f, .97f, 1f);
            trayKeyCount.resizeTextForBestFit = true;
            trayKeyCount.resizeTextMinSize = 9;
            trayKeyCount.resizeTextMaxSize = 16;
            trayKeyBadge.gameObject.SetActive(false);
            trayContainer = NewRect("Tray Slots", trayPanel);
            Place(trayContainer, .02f, .04f, .98f, .75f);

            var boosts = NewRect("Booster row", gameScreen);
            Place(boosts, .035f, .006f, .965f, .072f);
            AddBoosterButton(boosts, "More Slot", .018f, .318f, game.MoreSlot, FromHex("68DDEE"), "slot", FlowGame.BoosterKind.Slot, FlowGame.MoreSlotPrice);
            AddBoosterButton(boosts, "Sweet Pick", .35f, .655f, game.SweetPick, FromHex("FF9EB7"), "candy", FlowGame.BoosterKind.SweetPick, FlowGame.SweetPickPrice);
            AddBoosterButton(boosts, "UFO", .685f, .982f, game.UFO, FromHex("B8A3F4"), "ufo", FlowGame.BoosterKind.Ufo, FlowGame.UfoPrice);


            slimeCave = AddImageBox(gameScreen, "Slime cave", .397f, .407f, .603f, CaveTop, FromHex("AA725B"));
            AddImageBox(slimeCave, "Cave stone", .035f, .13f, .965f, .98f, FromHex("DAA384"));
            AddImageBox(slimeCave, "Cave opening", .21f, .10f, .79f, .80f, FromHex("573132"));
            AddImageBox(slimeCave, "Cave floor", .17f, .03f, .83f, .16f, FromHex("BB8368"));

            slimeLayer = NewRect("Slime animation layer", gameScreen);
            Stretch(slimeLayer);

            outcomeOverlay = NewRect("Level Outcome Overlay", gameScreen);
            Stretch(outcomeOverlay);
            var dim = AddImage(outcomeOverlay, "Dim", new Color(.20f, .11f, .21f, .74f));
            dim.raycastTarget = true;
            Stretch(dim.rectTransform);
            var outcomePanel = AddImageBox(outcomeOverlay, "Outcome Panel", .13f, .35f, .87f, .66f, panel);
            outcomeTitle = AddText(outcomePanel, "Outcome Title", "", 38, FontStyle.Bold, accent, TextAnchor.MiddleCenter);
            Place(outcomeTitle.rectTransform, .06f, .65f, .94f, .9f);
            outcomeDescription = AddText(outcomePanel, "Outcome Description", "", 19, FontStyle.Normal, titleColor, TextAnchor.MiddleCenter);
            Place(outcomeDescription.rectTransform, .065f, .3f, .935f, .68f);
            AddButton(outcomePanel, "HOME", .07f, .06f, .42f, .27f, game.ReturnHome);
            outcomeAction = AddButton(outcomePanel, "", .45f, .06f, .93f, .27f, () =>
            {
                if (game.IsSuccess) game.NextLevel();
                else game.Restart();
            }, FromHex("5DDB91"));
            outcomeOverlay.gameObject.SetActive(false);

            pauseOverlay = NewRect("Pause Overlay", gameScreen);
            Stretch(pauseOverlay);
            var pauseDim = AddImage(pauseOverlay, "Modal Backdrop", new Color(.20f, .11f, .21f, .74f), false);
            Stretch(pauseDim.rectTransform);
            pauseDim.raycastTarget = true;
            var pausePanel = AddImageBox(pauseOverlay, "Pause Panel", .13f, .33f, .87f, .67f, panel);
            var pauseTitle = AddText(pausePanel, "Pause Title", "PAUSED", 40, FontStyle.Bold, accent, TextAnchor.MiddleCenter);
            Place(pauseTitle.rectTransform, .1f, .71f, .9f, .95f);
            var resume = AddButton(pausePanel, "RESUME", .11f, .47f, .89f, .68f, () => SetPaused(false), FromHex("5DDB91"));
            AddButton(pausePanel, "RESTART", .065f, .095f, .345f, .35f, game.Restart);
            AddButton(pausePanel, "HOME", .36f, .095f, .64f, .35f, game.ReturnHome);
            var clear = AddFeaturePanel("Clear all data?", "gear", "Reset saved progress");
            AddFeatureText(clear, "This erases gold, level progress and settings.", .37f, .66f);
            AddButton(clear, "CANCEL", .10f, .10f, .48f, .27f, CloseFeatures);
            AddButton(clear, "CLEAR ALL", .52f, .10f, .90f, .27f, game.ClearSavedProgress, FromHex("FF8795"));
            AddButton(pausePanel, "CLEAR ALL", .655f, .095f, .935f, .35f, () => OpenFeature(clear), FromHex("FF8795"));
            BuildFeatureMenus(pausePanel);
            BuildSpeedMenu();
            SetPaused(false);
            RefreshViewport();
            EnsureTraySlots();
        }

        private readonly List<(FlowGame.BoosterKind Kind, int Price, Text Count, RectTransform Cost, RectTransform Ad)> boosterStates =
            new List<(FlowGame.BoosterKind, int, Text, RectTransform, RectTransform)>();

        private void AddBoosterButton(Transform parent, string label, float left, float right,
            Action action, Color tone, string symbol, FlowGame.BoosterKind kind, int price)
        {
            var tile = AddSquareTile(parent, label, left, .08f, right, .97f);
            tile.localScale = Vector3.one * 1.10f;
            var hit = tile.GetComponent<Image>();
            hit.raycastTarget = true;
            AddTileLayers(tile, false);
            TintTile(hit, tone);
            var button = tile.gameObject.AddComponent<Button>();
            button.targetGraphic = raisedTiles[hit].Face;
            button.onClick.AddListener(() =>
            {
                game.Audio.Play(FlowAudio.Cue.Tap);
                action();
            });
            AddBoosterArt(tile, symbol);

            var countBadge = AddImageBox(tile, "Uses badge", .66f, -.02f, 1.07f, .34f, FromHex("B62540"));
            var count = AddBoosterLabel(countBadge, "", Color.white, .03f, .02f, .97f, .98f);
            var cost = AddImageBox(tile, "Gold cost", .09f, .02f, .91f, .31f, FromHex("FFF3D3"));
            AddIcon(cost, "coin", .06f, .07f, .34f, .93f).color = FromHex("9B560D");
            AddBoosterLabel(cost, price.ToString(), FromHex("55320F"), .33f, .01f, .96f, .99f);
            var ad = AddImageBox(tile, "Ad badge", .49f, .70f, 1.07f, 1.04f, FromHex("FFF3DF"));
            var playBadge = AddImageBox(ad, "Play background", .04f, .15f, .45f, .85f, FromHex("614870"));
            AddIcon(playBadge, "play", .1f, .1f, .9f, .9f).color = Color.white;
            AddBoosterLabel(ad, "AD", FromHex("B62540"), .46f, .01f, .97f, .99f);
            boosterStates.Add((kind, price, count, cost, ad));
        }

        private Text AddBoosterLabel(Transform parent, string value, Color color, float left, float bottom, float right, float top)
        {
            var label = AddText(parent, "Booster status", value, 21, FontStyle.Bold, color, TextAnchor.MiddleCenter);
            Place(label.rectTransform, left, bottom, right, top);
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 8;
            label.resizeTextMaxSize = 21;
            return label;
        }

        private void RefreshBoosterStates()
        {
            foreach (var badge in boosterStates)
            {
                int uses = game.BoosterUses(badge.Kind);
                badge.Count.transform.parent.gameObject.SetActive(uses > 0);
                if (uses > 0) badge.Count.text = uses.ToString();
                badge.Cost.gameObject.SetActive(uses == 0 && game.Gold >= badge.Price);
                badge.Ad.gameObject.SetActive(uses == 0 && game.Gold < badge.Price);
            }
        }


        private void AddBoosterArt(Transform parent, string symbol)
        {
            var art = NewRect("Booster artwork", parent);
            Place(art, .08f, .14f, .92f, .99f);
            AddImageBox(art, "Cream badge", .03f, .05f, .97f, .95f, FromHex("FFF3DF"));
            switch (symbol)
            {
                case "slot":
                    AddImageBox(art, "Slot edge", .18f, .18f, .82f, .71f, FromHex("875775"));
                    AddImageBox(art, "Slot face", .23f, .27f, .77f, .75f, FromHex("FFAC9A"));
                    AddImageBox(art, "Plus upright", .43f, .31f, .57f, .84f, FromHex("328654"));
                    AddImageBox(art, "Plus crossbar", .26f, .48f, .74f, .66f, FromHex("328654"));
                    break;
                case "candy":
                    AddImageBox(art, "Palm", .32f, .24f, .79f, .58f, FromHex("F7AA36"));
                    var finger = AddImageBox(art, "Pointing finger", .38f, .42f, .54f, .85f, FromHex("FFD56B"));
                    finger.localRotation = Quaternion.Euler(0f, 0f, 25f);
                    var thumb = AddImageBox(art, "Thumb", .20f, .33f, .47f, .48f, FromHex("FFD56B"));
                    thumb.localRotation = Quaternion.Euler(0f, 0f, -25f);
                    AddImageBox(art, "Cuff", .45f, .18f, .77f, .31f, FromHex("C46B35"));
                    break;
                default:
                    AddImageBox(art, "Glass dome", .32f, .46f, .68f, .82f, FromHex("65D7E3"));
                    AddImageBox(art, "Glass shine", .39f, .64f, .52f, .76f, FromHex("EDFFFF"));
                    AddImageBox(art, "Saucer underside", .16f, .24f, .84f, .47f, FromHex("58478A"));
                    AddImageBox(art, "Saucer rim", .12f, .38f, .88f, .56f, FromHex("9C86E8"));
                    AddImageBox(art, "Center light", .44f, .38f, .56f, .50f, FromHex("FFE17A"));
                    break;
            }
        }

        private void BuildSpeedMenu()
        {
            speedMenu = AddFeaturePanel("Game speed", "speed", "Choose a speed for this attempt.");
            for (int i = 0; i < speedOptions.Length; i++)
            {
                int speed = i + 1;
                float y = .57f - .15f * i;
                speedOptions[i] = AddButton(speedMenu, "", .1f, y, .9f, y + .12f,
                    () => ChooseSpeed(speed));
                speedAdIcons[i] = AddIcon(speedOptions[i].transform.parent, "play", .085f, .24f, .18f, .76f);
            }
            buySpeed2 = AddButton(speedMenu, "", .1f, .121f, .9f, .232f, () =>
            {
                string error = game.BuySpeed2();
                if (error == null) CloseFeatures();
                else speedFeedback.text = error;
            });
            speedFeedback = AddText(speedMenu, "Ad status", "", 19, FontStyle.Bold, secondary, TextAnchor.MiddleCenter);
            Place(speedFeedback.rectTransform, .08f, .013f, .92f, .11f);
        }

        private static string SpeedText(int tier) =>
            FlowGame.SpeedMultiplier(tier).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "\u00D7";

        private void OpenSpeedMenu()
        {
            for (int i = 0; i < speedOptions.Length; i++)
            {
                int speed = i + 1;
                speedOptions[i].text = SpeedText(speed) + (game.GameplaySpeed == speed ? "   ACTIVE" :
                    game.IsSpeedUnlocked(speed) ? "" : "   WATCH AD");
            }
            for (int i = 0; i < speedOptions.Length; i++)
                speedAdIcons[i].gameObject.SetActive(!game.IsSpeedUnlocked(i + 1));
            speedFeedback.text = "";
            OpenFeature(speedMenu);
            lastSpeedPurchaseState = int.MinValue;
            RefreshSpeedPurchase();
        }

        public void RefreshSpeedPurchase()
        {
            if (!speedMenu.parent.gameObject.activeSelf) return;
            int seconds = Mathf.CeilToInt((float)game.PaidSpeed2Remaining.TotalSeconds);
            int state = seconds > 0 ? seconds : game.IsSpeedUnlocked(2) ? -1 : 0;
            if (state == lastSpeedPurchaseState) return;
            lastSpeedPurchaseState = state;
            buySpeed2.transform.parent.GetComponent<Button>().interactable = state == 0;
            buySpeed2.transform.parent.gameObject.SetActive(state > 0 || state == 0 && game.Gold >= FlowGame.Speed2Price);
            speedAdIcons[1].gameObject.SetActive(state == 0);
            if (state > 0) buySpeed2.text = $"{SpeedText(2)} TIME LEFT   {seconds / 60:00}:{seconds % 60:00}";
            else buySpeed2.text = "BUY " + SpeedText(2) + " · 15 MIN · " + FlowGame.Speed2Price + " GOLD";
            speedOptions[1].text = SpeedText(2) + (state == 0 ? "   WATCH AD" : game.GameplaySpeed == 2 ? "   ACTIVE" : "");
        }

        private void ChooseSpeed(int speed)
        {
            if (game.IsSpeedAdPending) return;
            speedFeedback.text = game.IsSpeedUnlocked(speed) ? "" : "Opening rewarded ad…";
            game.SelectGameplaySpeed(speed, error =>
            {
                if (error != null)
                {
                    speedFeedback.text = error;
                    return;
                }
                speedLabel.text = SpeedText(game.GameplaySpeed);
                CloseFeatures();
            });
        }

        private void BuildFeatureMenus(RectTransform pausePanel)
        {
            var settings = AddFeaturePanel("Settings", "gear", "Sound");
            musicToggle = AddAudioToggle(settings, "Music", .54f, () => game.Audio.MusicEnabled, game.Audio.SetMusic);
            effectsToggle = AddAudioToggle(settings, "Sound effects", .34f, () => game.Audio.EffectsEnabled, game.Audio.SetEffects);

            var daily = AddFeaturePanel("Daily Reward", "gift", "Reward calendar");
            for (int day = 1; day <= 7; day++)
            {
                float left = .055f + (day - 1) * .129f;
                var tile = AddImageBox(daily, "Day " + day, left, .49f, left + .113f, .71f, card);
                AddIcon(tile, "gift", .18f, .3f, .82f, .88f);
                var dayNumber = AddText(tile, "Day number", day.ToString(), 19, FontStyle.Bold, titleColor, TextAnchor.MiddleCenter);
                Place(dayNumber.rectTransform, 0, .04f, 1, .33f);
            }
            AddFeatureText(daily, "No reward schedule is available.", .30f, .46f);

            var rank = AddFeaturePanel("Rank", "trophy", "Leaderboard");
            var headings = AddImageBox(rank, "Leaderboard headings", .08f, .58f, .92f, .73f, card);
            var place = AddText(headings, "Rank column", "RANK", 17, FontStyle.Bold, titleColor, TextAnchor.MiddleCenter);
            Place(place.rectTransform, 0, 0, .23f, 1);
            var player = AddText(headings, "Player column", "PLAYER", 17, FontStyle.Bold, titleColor, TextAnchor.MiddleLeft);
            Place(player.rectTransform, .26f, 0, .68f, 1);
            var score = AddText(headings, "Score column", "SCORE", 17, FontStyle.Bold, titleColor, TextAnchor.MiddleCenter);
            Place(score.rectTransform, .7f, 0, 1, 1);
            AddFeatureText(rank, "No standings are available.", .32f, .56f);

            var pass = AddFeaturePanel("Battle Pass", "pass", "Season rewards");
            var tracks = AddImageBox(pass, "Pass tracks", .08f, .52f, .92f, .73f, card);
            var free = AddText(tracks, "Free track", "FREE", 18, FontStyle.Bold, titleColor, TextAnchor.MiddleCenter);
            var premium = AddText(tracks, "Premium track", "PREMIUM", 18, FontStyle.Bold, accent, TextAnchor.MiddleCenter);
            Place(free.rectTransform, 0, 0, .5f, 1);
            Place(premium.rectTransform, .5f, 0, 1, 1);
            AddFeatureText(pass, "No active season.", .30f, .50f);

            AddHeaderSettingsButton(home, () => OpenFeature(settings));
            AddIconButton(pausePanel, "Settings", "gear", .81f, .76f, .95f, .95f, () => OpenFeature(settings));
            AddIconButton(home, "Daily Reward", "gift", .055f, .023f, .34f, .098f, () => OpenFeature(daily), true);
            AddIconButton(home, "Rank", "trophy", .357f, .023f, .643f, .098f, () => OpenFeature(rank), true);
            AddIconButton(home, "Battle Pass", "pass", .66f, .023f, .945f, .098f, () => OpenFeature(pass), true);
        }

        private RectTransform AddFeaturePanel(string title, string icon, string subtitle)
        {
            var overlay = NewRect(title + " overlay", contentArea);
            Stretch(overlay);
            var dim = AddImage(overlay, "Backdrop", new Color(.20f, .11f, .21f, .74f), false);
            Stretch(dim.rectTransform);
            dim.raycastTarget = true;
            var body = AddImageBox(overlay, title, .08f, .28f, .92f, .73f, panel);
            AddIcon(body, icon, .06f, .8f, .20f, .95f);
            var label = AddText(body, "Title", title, 32, FontStyle.Bold, accent, TextAnchor.MiddleLeft);
            Place(label.rectTransform, .23f, .8f, .82f, .96f);
            AddIconButton(body, "Close " + title, "close", .83f, .82f, .96f, .95f, CloseFeatures);
            AddFeatureText(body, subtitle, .72f, .81f);
            featurePanels.Add(overlay);
            overlay.gameObject.SetActive(false);
            return body;
        }

        private Text AddAudioToggle(RectTransform parent, string label, float y, Func<bool> enabled, Action<bool> apply)
        {
            var title = AddText(parent, label + " label", label, 23, FontStyle.Bold, titleColor, TextAnchor.MiddleLeft);
            Place(title.rectTransform, .1f, y, .57f, y + .15f);
            Text toggle = null;
            toggle = AddButton(parent, enabled() ? "ON" : "OFF", .62f, y, .9f, y + .145f, () =>
            {
                apply(!enabled());
                toggle.text = enabled() ? "ON" : "OFF";
            });
            return toggle;
        }

        private void AddFeatureText(RectTransform parent, string text, float bottom, float top)
        {
            var label = AddText(parent, "Description", text, 20, FontStyle.Normal, secondary, TextAnchor.MiddleCenter);
            Place(label.rectTransform, .08f, bottom, .92f, top);
        }

        private void OpenFeature(RectTransform body)
        {
            CloseFeatures();
            body.parent.gameObject.SetActive(true);
        }

        private void CloseFeatures()
        {
            if (game.IsSpeedAdPending) return;
            foreach (var feature in featurePanels) feature.gameObject.SetActive(false);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        private Text AddGoldCounter(RectTransform parent, bool compact = false)
        {
            var frame = AddImageBox(parent, "Gold frame", compact ? .615f : .58f, compact ? .946f : .941f,
                .777f, compact ? .984f : .989f, FromHex("FFD66A"));
            var shadow = frame.gameObject.AddComponent<Shadow>();
            shadow.effectColor = FromHex("BD7937");
            shadow.effectDistance = new Vector2(0f, -3f);
            AddIcon(frame, "coin", .07f, .16f, .31f, .84f);
            var balance = AddText(frame, "Gold balance", "", 21, FontStyle.Bold, titleColor, TextAnchor.MiddleCenter);
            balance.resizeTextForBestFit = true;
            balance.resizeTextMinSize = 9;
            balance.resizeTextMaxSize = 21;
            Place(balance.rectTransform, .32f, .08f, .94f, .92f);
            return balance;
        }

        private void AddHeaderSettingsButton(Transform parent, Action action) =>
            AddIconButton(parent, "Settings", "gear", .80f, .941f, .956f, .989f, action);

        private void AddIconButton(Transform parent, string label, string icon, float x0, float y0, float x1, float y1,
            Action action, bool showLabel = false)
        {
            Color tone = FromHex(icon switch
            {
                "gear" => "CBB5FA",
                "gift" => "FFABD0",
                "trophy" => "FFC64C",
                "pass" => "92E1BF",
                "pause" => "FFB17F",
                "close" => "FF8795",
                _ => "9ADCF8"
            });
            RectTransform iconSlot = null;
            if (!showLabel)
            {
                iconSlot = NewRect(label + " slot", parent);
                Place(iconSlot, x0, y0, x1, y1);
            }
            var text = showLabel
                ? AddButton(parent, label, x0, y0, x1, y1, action, tone)
                : AddButton(iconSlot, label, 0f, 0f, 1f, 1f, action, tone);
            var button = text.transform.parent;
            if (showLabel)
            {
                Place(text.rectTransform, .06f, .06f, .94f, .39f);
                AddIcon(button, icon, .25f, .43f, .75f, .91f).color = text.color;
            }
            else
            {
                text.enabled = false;
                var fit = button.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                fit.aspectRatio = 1f;
                AddIcon(button, icon, .14f, .14f, .86f, .86f).color = text.color;
            }
        }

        private Image AddIcon(Transform parent, string icon, float x0, float y0, float x1, float y1)
        {
            if (!featureIcons.TryGetValue(icon, out var sprite))
            {
                string pattern = icon switch
                {
                    "coin" => "001111100 011000110 110010011 110110011 110010011 110010011 110111011 011000110 001111100",
                    "key" => "001111000 011001100 110000110 110000110 011001100 001111000 000110000 000111100 000111000",
                    "ice-crack" => "110000001 011000011 001100110 000111100 000010000 000011000 000001100 000000110 000000011",
                    "swap-arrow" => "000001000 000001100 011111110 011111111 000000000 000000000 000000000 000000000 000000000",
                    "snowflake" => "000010000 010010010 001010100 000111000 111111111 000111000 001010100 010010010 000010000",
                    "gear" => "000111000 010111010 011111110 111000111 111000111 111000111 011111110 010111010 000111000",
                    "gift" => "001010100 000101000 111111111 111101111 000000000 011101110 011101110 011101110 011111110",
                    "trophy" => "001111100 111111111 101111101 011111110 001111100 000111000 000010000 000111000 001111100",
                    "pass" => "001111100 011111110 111010111 110000011 111000111 110101011 111111111 011111110 001111100",
                    "play" => "000000000 001000000 001100000 001110000 001111000 001110000 001100000 001000000 000000000",
                    "slot" => "111111111 100000001 100010001 100010001 101111101 100010001 100010001 100000001 111111111",
                    "candy" => "000000001 000001111 001111110 011111000 011111000 011111000 011111100 111100000 100000000",
                    "ufo" => "000000000 000111000 001000100 001000100 011111110 110101011 011111110 001010100 000000000",
                    "pause" => "000000000 011000110 011000110 011000110 011000110 011000110 011000110 011000110 000000000",
                    "speed" => "000000000 000000000 010010000 011011000 011101100 011011000 010010000 000000000 000000000",
                    "left" => "000000000 000010000 000110000 001100000 011111110 001100000 000110000 000010000 000000000",
                    "right" => "000000000 000010000 000011000 000001100 011111110 000001100 000011000 000010000 000000000",
                    _ => "000000000 011000110 001101100 000111000 000010000 000111000 001101100 011000110 000000000"
                };
                var rows = pattern.Split(' ');
                var texture = new Texture2D(9, 9, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                for (int y = 0; y < 9; y++)
                    for (int x = 0; x < 9; x++)
                        texture.SetPixel(x, 8 - y, rows[y][x] == '1' ? Color.white : Color.clear);
                texture.Apply(false, true);
                sprite = Sprite.Create(texture, new Rect(0, 0, 9, 9), new Vector2(.5f, .5f));
                featureIcons.Add(icon, sprite);
            }
            var image = AddImage(parent, icon + " icon", accent, false);
            image.sprite = sprite;
            image.preserveAspect = true;
            Place(image.rectTransform, x0, y0, x1, y1);
            return image;
        }

        public void RefreshViewport()
        {
            float gap = BoardCaveGapPixels / Mathf.Max(.01f, canvas.scaleFactor) + BoardShadowDepth;
            if (!Mathf.Approximately(boardSlot.offsetMin.y, gap))
                boardSlot.offsetMin = new Vector2(0f, gap);
            var safe = Screen.safeArea;
            float bottom = Mathf.Max(safe.yMin, Screen.height * AdBannerHeightFraction);
            float width = Mathf.Min(safe.width, Screen.height * .8f);
            float left = safe.center.x - width * .5f;
            var viewport = Rect.MinMaxRect(left / Screen.width, bottom / Screen.height,
                (left + width) / Screen.width, safe.yMax / Screen.height);
            if (viewport == previousViewport) return;
            previousViewport = viewport;
            Place(contentArea, viewport.xMin, viewport.yMin, viewport.xMax, viewport.yMax);
            if (gameScreen.gameObject.activeInHierarchy)
            {
                Canvas.ForceUpdateCanvases();
                ShowTray();
            }
        }

        public void ShowHome()
        {
            CloseFeatures();
            SetPaused(false);
            SwitchScreen(homeCanvas);
            game.Audio.PlayMusic(false);
            musicToggle.text = game.Audio.MusicEnabled ? "ON" : "OFF";
            effectsToggle.text = game.Audio.EffectsEnabled ? "ON" : "OFF";
            homeGold.text = game.Gold.ToString();
            homeLevel.text = "LEVEL " + game.LevelNumber;
            levelInput.SetTextWithoutNotify(game.LevelNumber.ToString());
            homeFeedback.text = "";
        }

        public void ShowGame()
        {
            CloseFeatures();
            SwitchScreen(gameCanvas);
            game.Audio.PlayMusic(true);
            SetPaused(false);
            boardFrame.gameObject.SetActive(false);
            boardImage.enabled = false;
            keyMarkers.gameObject.SetActive(false);
            cookieMarkers.gameObject.SetActive(false);
        }

        private void SwitchScreen(CanvasGroup incoming)
        {
            if (visibleScreen == incoming) return;
            if (visibleScreen == null)
            {
                visibleScreen = incoming;
                home.gameObject.SetActive(incoming == homeCanvas);
                gameScreen.gameObject.SetActive(incoming == gameCanvas);
                return;
            }

            outgoingScreen = visibleScreen;
            visibleScreen = incoming;
            screenTransitionTime = 0f;
            outgoingScreen.interactable = outgoingScreen.blocksRaycasts = false;
            incoming.interactable = incoming.blocksRaycasts = false;
            incoming.alpha = 0f;
            incoming.transform.SetSiblingIndex(Mathf.Max(home.GetSiblingIndex(), gameScreen.GetSiblingIndex()));
            incoming.gameObject.SetActive(true);
            TickScreenTransition(0f);
        }

        public void TickScreenTransition(float deltaTime)
        {
            if (outgoingScreen == null) return;
            screenTransitionTime += deltaTime;
            float progress = Mathf.Clamp01(screenTransitionTime / ScreenTransitionDuration);
            float eased = progress * progress * (3f - 2f * progress);
            float slide = Mathf.Min(64f, contentArea.rect.width * .10f);
            if (visibleScreen == homeCanvas) slide = -slide;
            ((RectTransform)visibleScreen.transform).anchoredPosition = Vector2.right * (slide * (1f - eased));
            ((RectTransform)outgoingScreen.transform).anchoredPosition = Vector2.left * (slide * eased);
            visibleScreen.alpha = eased;
            outgoingScreen.alpha = 1f - eased;
            if (progress < 1f) return;

            outgoingScreen.gameObject.SetActive(false);
            ((RectTransform)outgoingScreen.transform).anchoredPosition = Vector2.zero;
            outgoingScreen = null;
            visibleScreen.interactable = visibleScreen.blocksRaycasts = true;
        }

        private void SetPaused(bool paused)
        {
            pauseOverlay.gameObject.SetActive(paused);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        private void BrowseLevel(int step)
        {
            if (!int.TryParse(levelInput.text, out int number)) number = game.LevelNumber;
            int maxLevel = FlowLevelRepository.MaxLevel;
            levelInput.text = Mathf.Clamp(Mathf.Clamp(number, 1, maxLevel) + step, 1, maxLevel).ToString();
            homeFeedback.text = "";
        }

        public void ShowBoard(FlowBoard newBoard)
        {
            boardImage.enabled = true;
            keyMarkers.gameObject.SetActive(true);
            cookieMarkers.gameObject.SetActive(true);
            ResetSlimeAnimations();
            board = newBoard;
            displayPalette = newBoard == null ? null : newBoard.Palette;
            DestroyChildren(keyMarkers);
            DestroyChildren(cookieMarkers);
            areaCounters.Clear();
            bigCounters.Clear();
            if (boardTexture != null) UnityEngine.Object.Destroy(boardTexture);
            if (newBoard == null) { boardImage.texture = null; return; }
            boardTexture = new Texture2D(board.Width * TilePixels, board.Height * TilePixels, TextureFormat.RGBA32, false);
            boardTexture.filterMode = FilterMode.Point;
            boardTexture.wrapMode = TextureWrapMode.Clamp;
            RedrawBoardPixels();
            boardImage.texture = boardTexture;
            float framedWidth = board.Width + 2f;
            float framedHeight = board.Height + 2f;
            float insetX = 1f / framedWidth;
            float insetY = 1f / framedHeight;
            boardFrame.aspectRatio = framedWidth / framedHeight;
            Place(boardImage.rectTransform, insetX, insetY, 1f - insetX, 1f - insetY);
            boardFrame.gameObject.SetActive(true);
            CreateBoardCounters();
        }

        public void PaintCell(PixelCell cell)
        {
            if (boardTexture == null || cell == null) return;
            DrawTile(cell, cell.X, cell.Y);
            DrawTile(board.CellAt(cell.X - 1, cell.Y), cell.X - 1, cell.Y);
            DrawTile(board.CellAt(cell.X + 1, cell.Y), cell.X + 1, cell.Y);
            DrawTile(board.CellAt(cell.X, cell.Y - 1), cell.X, cell.Y - 1);
            DrawTile(board.CellAt(cell.X, cell.Y + 1), cell.X, cell.Y + 1);
            if (cell.Kind == "KeyTopBlockDef") RefreshKeyMarkers();
        }

        public void FlushBoard() { if (boardTexture != null) boardTexture.Apply(false, false); }

        public void RedrawBoardPixels()
        {
            courierRoutes = null;
            if (boardTexture == null || board == null) return;
            for (int y = 0; y < board.Height; y++)
                for (int x = 0; x < board.Width; x++) DrawTile(board.CellAt(x, y), x, y);
            FlushBoard();
            RefreshKeyMarkers();
        }

        private void RefreshKeyMarkers()
        {
            DestroyChildren(keyMarkers);
            if (board == null) return;
            for (int y = 0; y < board.Height; y++)
                for (int x = 0; x < board.Width; x++)
                {
                    var cell = board.CellAt(x, y);
                    if (cell == null || cell.IsCleared || cell.Kind != "KeyTopBlockDef" ||
                        board.IsCookieCovered(cell) || board.IsObstacleCovered(cell)) continue;

                    var anchor = new Vector2((x + .5f) / board.Width, 1f - (y + .5f) / board.Height);
                    var marker = AddImage(keyMarkers, "Key marker", FromHex("FFD761"), false);
                    marker.rectTransform.anchorMin = marker.rectTransform.anchorMax = anchor;
                    marker.rectTransform.sizeDelta = new Vector2(9, 9);
                    marker.rectTransform.anchoredPosition = Vector2.zero;
                    marker.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);

                    var badge = AddImage(keyMarkers, "Key badge", FromHex("322334"));
                    badge.rectTransform.anchorMin = badge.rectTransform.anchorMax = anchor;
                    badge.rectTransform.sizeDelta = new Vector2(42, 24);
                    badge.rectTransform.anchoredPosition = new Vector2(anchor.x <= .5f ? 30f : -30f, 0f);
                    var label = AddText(badge.transform, "Key label", "KEY", 15, FontStyle.Bold,
                        FromHex("FFD761"), TextAnchor.MiddleCenter);
                    Stretch(label.rectTransform);
                }
        }

        private void CreateBoardCounters()
        {
            foreach (var overlay in board.Overlays)
            {
                bool obstacle = overlay?.@class == "ObstacleOverlayDefinition";
                if ((!obstacle && overlay?.@class != "CookieOverlayDefinition") || overlay.data?.coveredPositions == null) continue;
                int threshold = obstacle ? overlay.data.requiredHits : overlay.data.requiredBlocksToRelease;
                if (threshold <= 0) continue;

                var center = Vector2.zero;
                int count = 0;
                foreach (var p in overlay.data.coveredPositions)
                {
                    var cell = board.CellAt(p.x, p.z);
                    if (!(obstacle ? board.IsObstacleCovered(cell) : board.IsCookieCovered(cell))) continue;
                    center += new Vector2(p.x, p.z);
                    count++;
                }
                if (count == 0) continue;
                center /= count;
                var nearest = center;
                float bestDistance = float.PositiveInfinity;
                foreach (var p in overlay.data.coveredPositions)
                {
                    var cell = board.CellAt(p.x, p.z);
                    if (!(obstacle ? board.IsObstacleCovered(cell) : board.IsCookieCovered(cell))) continue;
                    var point = new Vector2(p.x, p.z);
                    float distance = (point - center).sqrMagnitude;
                    if (distance >= bestDistance) continue;
                    nearest = point;
                    bestDistance = distance;
                }
                bool rocketHits = obstacle && !overlay.data.countNormalHits;
                var label = AddBoardCounter(nearest, obstacle ? FromHex("3A414F") : FromHex("523322"),
                    obstacle ? 104 : 72);
                areaCounters.Add((label, threshold, obstacle, rocketHits));
            }
            foreach (var block in board.BigBlocks)
            {
                if (block.Cells.Count == 0) continue;
                var center = Vector2.zero;
                foreach (var cell in block.Cells) center += new Vector2(cell.X, cell.Y);
                bigCounters.Add((AddBoardCounter(center / block.Cells.Count, FromHex("282547"), 66), block));
            }
            UpdateBoardCounters();
        }

        private Text AddBoardCounter(Vector2 center, Color color, float width)
        {
            var badge = AddImage(cookieMarkers, "Board requirement", color);
            var anchor = new Vector2((center.x + .5f) / board.Width, 1f - (center.y + .5f) / board.Height);
            badge.rectTransform.anchorMin = badge.rectTransform.anchorMax = anchor;
            badge.rectTransform.sizeDelta = new Vector2(width, 26);
            var label = AddText(badge.transform, "Remaining", "", 14, FontStyle.Bold,
                FromHex("FFF0CF"), TextAnchor.MiddleCenter);
            Stretch(label.rectTransform);
            return label;
        }

        private void UpdateBoardCounters()
        {
            if (board == null) return;
            int cleared = board.InitialColoredCount - board.Remaining;
            foreach (var (label, threshold, obstacle, rocketHits) in areaCounters)
            {
                int remaining = threshold - (rocketHits ? board.ObstacleHits : cleared);
                label.transform.parent.gameObject.SetActive(remaining > 0);
                if (remaining > 0) label.text = remaining + (rocketHits ? " ROCKET HITS" : obstacle ? " TILE HITS" : " LEFT");
            }
            foreach (var (label, block) in bigCounters)
            {
                bool visible = false;
                foreach (var cell in block.Cells)
                    if (!cell.IsCleared && !board.IsCookieCovered(cell) && !board.IsObstacleCovered(cell))
                    { visible = true; break; }
                label.transform.parent.gameObject.SetActive(visible);
                if (visible) label.text = block.Hidden ? "?" : block.Remaining + " HP";
            }
        }

        private void DrawTile(PixelCell cell, int x, int y)
        {
            if (board == null || boardTexture == null || x < 0 || y < 0 || x >= board.Width || y >= board.Height) return;
            var p = new Color32[TilePixels * TilePixels];
            Color c = boardSurface;
            bool drawn = cell != null && !cell.IsCleared;
            bool shadowFromLeft = !drawn && HasVisibleTile(x - 1, y);
            bool shadowFromTop = !drawn && HasVisibleTile(x, y - 1);
            bool cookie = drawn && board.IsCookieCovered(cell);
            bool obstacle = drawn && board.IsObstacleCovered(cell);
            bool concealed = drawn && !cookie && !obstacle && board.IsConcealed(cell);
            var mark = concealed && cell.Group == null ? HiddenTileMark
                : drawn && !cookie && !obstacle && cell.Kind == "KeyTopBlockDef" ? KeyTileMark : null;
            if (drawn)
            {
                if (cell.Kind == "WallTopBlockDef") c = FromHex("3C4857");
                else if (obstacle) c = FromHex("747982");
                else if (cookie) c = FromHex("C78A49");
                else if (concealed) c = FromHex("76549C");
                else
                {
                    c = DisplayColor(cell.ColorId);
                    if (cell.Kind == "FrozenTopBlockDef" && !board.CanMeltFrozen) c = Color.Lerp(c, new Color(.49f, .85f, 1f), .58f);
                    if (cell.Kind == "KeyTopBlockDef") c = Color.Lerp(c, Color.yellow, .65f);
                    if (cell.Kind == "BigTopBlockDef" || cell.Kind == "CaveTopBlockDef") c = Color.Lerp(c, Color.white, .18f);
                }
            }
            for (int py = 0; py < TilePixels; py++)
                for (int px = 0; px < TilePixels; px++)
                {
                    Color v = c;
                    if (drawn)
                    {
                        if (py == 0 || px == TilePixels - 1) v = Color.Lerp(c, Color.black, .17f);
                        else if (py == TilePixels - 1 || px == 0) v = Color.Lerp(c, Color.white, .08f);
                        if (cell.Kind == "WallTopBlockDef") v *= .75f;
                    }
                    else if ((shadowFromLeft && px < 2) || (shadowFromTop && py >= TilePixels - 2))
                    {
                        bool nearEdge = (shadowFromLeft && px == 0) || (shadowFromTop && py == TilePixels - 1);
                        v = Color.Lerp(c, tileShadow, nearEdge ? .27f : .12f);
                    }
                    int markRow = TilePixels - 1 - py;
                    if (mark != null && markRow < mark.Length && px >= 1 && px <= 4 &&
                        mark[markRow][px - 1] == '1')
                        v = concealed ? Color.white : FromHex("302841");
                    if (cookie && ((px == 2 && py == 4) || (px == 4 && py == 2))) v = FromHex("5F3929");
                    if (drawn && !cookie && !obstacle && cell.Group != null &&
                        (px == 0 && !SameBigBlock(cell, x - 1, y) ||
                         px == TilePixels - 1 && !SameBigBlock(cell, x + 1, y) ||
                         py == 0 && !SameBigBlock(cell, x, y + 1) ||
                         py == TilePixels - 1 && !SameBigBlock(cell, x, y - 1))) v = FromHex("DED4FF");
                    p[py * TilePixels + px] = v;
                }
            boardTexture.SetPixels32(x * TilePixels, (board.Height - y - 1) * TilePixels, TilePixels, TilePixels, p);
        }

        private bool HasVisibleTile(int x, int y)
        {
            var cell = board.CellAt(x, y);
            return cell != null && !cell.IsCleared;
        }

        private bool SameBigBlock(PixelCell cell, int x, int y)
        {
            var other = board.CellAt(x, y);
            return other != null && !other.IsCleared && other.Group == cell.Group;
        }

        public void UpdateAll()
        {
            gameGold.text = game.Gold.ToString();
            RefreshBoosterStates();
            speedLabel.text = SpeedText(game.GameplaySpeed);
            levelText.text = "LEVEL " + game.LevelNumber;
            UpdateBoardCounters();
            bool hasKeys = game.Board != null && game.Board.InitialKeys > 0;
            trayKeyBadge.gameObject.SetActive(hasKeys);
            if (hasKeys) trayKeyCount.text = game.Board.KeysObtained + "/" + game.Board.InitialKeys;
            ShowQueue();
            ShowTray();
            bool showOutcome = game.IsCompleted && !IsSlimeAnimating;
            if (showOutcome && !outcomeOverlay.gameObject.activeSelf)
                game.Audio.Play(game.IsSuccess ? FlowAudio.Cue.Win : FlowAudio.Cue.Lose);
            outcomeOverlay.gameObject.SetActive(showOutcome);
            if (showOutcome)
            {
                outcomeTitle.text = game.IsSuccess ? "LEVEL CLEAR!" : "NO MOVES LEFT";
                outcomeDescription.text = game.IsSuccess ? "+" + FlowGame.WinGold + " GOLD" : game.Message;
                outcomeAction.text = game.IsSuccess ? "NEXT LEVEL" : "RESTART";
            }
        }

        private const int PreviewRows = 2;
        private const float QueueRowHeight = .285f;
        private const float QueueRowPitch = 1f / (PreviewRows + 1);
        private readonly Dictionary<Image, RectTransform> swapIcons = new Dictionary<Image, RectTransform>();
        private readonly Dictionary<Image, (RectTransform Layer, Text Count)> iceOverlays =
            new Dictionary<Image, (RectTransform, Text)>();
        private readonly Dictionary<Image, (Image Side, Image Face, Image Highlight)> raisedTiles =
            new Dictionary<Image, (Image, Image, Image)>();

        private RectTransform AddSquareTile(Transform parent, string name, float left, float bottom, float right, float top)
        {
            var slot = NewRect(name + " layout", parent);
            Place(slot, left, bottom, right, top);
            var tile = AddImageBox(slot, name, 0f, 0f, 1f, 1f, card);
            var fit = tile.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = 1f;
            return tile;
        }

        private void AddTileLayers(RectTransform root, bool rim)
        {
            var depth = root.gameObject.AddComponent<Shadow>();
            depth.effectColor = new Color(.28f, .17f, .17f, .31f);
            depth.effectDistance = new Vector2(0f, -3f);
            if (rim)
                AddImageBox(root, "Ivory rim", .012f, .025f, .988f, .975f, FromHex("FFF9F1"));
            var side = rim ? AddImageBox(root, "Lower bevel", .039f, .057f, .961f, .954f, Color.white).GetComponent<Image>() : root.GetComponent<Image>();
            var face = AddImageBox(root, "Raised face", .055f, .17f, .945f, .95f, Color.white).GetComponent<Image>();
            var highlight = AddImageBox(root, "Upper sheen", .10f, .84f, .90f, .93f, Color.white).GetComponent<Image>();
            raisedTiles.Add(root.GetComponent<Image>(), (side, face, highlight));
        }

        private Color TintTile(Image tile, Color color)
        {
            var layers = raisedTiles[tile];
            tile.color = Color.Lerp(color, FromHex("292542"), .27f);
            layers.Side.color = tile.color;
            layers.Face.color = color;
            layers.Highlight.color = Color.Lerp(color, Color.white, .42f);
            return color;
        }

        private void ShowQueue()
        {
            int n = game.Queue == null ? 0 : game.Queue.Columns;
            if (queueImages.Count != n) RebuildQueue(n);
            for (int i = 0; i < n; i++)
            {
                var front = game.Queue.Peek(i);
                UpdateQueueCard(queueImages[i], queueLabels[i], front);
                frontLocks[i].Root.gameObject.SetActive(front != null && front.IsLocked(game.Board.KeysObtained));
                for (int row = 0; row < PreviewRows; row++)
                {
                    int index = i * PreviewRows + row;
                    var next = game.Queue.Peek(i, row + 1);
                    UpdateQueueCard(nextImages[index], nextLabels[index], next);
                    nextLocks[index].Root.gameObject.SetActive(next != null && next.IsLocked(game.Board.KeysObtained));
                }

            }
        }

        private void RebuildQueue(int columns)
        {
            foreach (var tile in queueImages) raisedTiles.Remove(tile);
            foreach (var tile in nextImages) raisedTiles.Remove(tile);
            iceOverlays.Clear();
            swapIcons.Clear();
            DestroyChildren(queueContainer);
            queueImages.Clear(); queueLabels.Clear(); nextImages.Clear(); nextLabels.Clear();
            frontLocks.Clear(); nextLocks.Clear();
            for (int i = 0; i < columns; i++)
            {
                float lo = i / (float)columns + .01f / columns;
                float hi = (i + 1) / (float)columns - .01f / columns;
                for (int row = 0; row < PreviewRows; row++)
                {
                    var bottom = AddQueueTile("Preview " + i + "-" + row, lo, hi, row + 1);
                    var bottomText = AddText(bottom, "Coming Next", "", 31, FontStyle.Bold, secondary, TextAnchor.MiddleCenter);
                    Place(bottomText.rectTransform, .12f, .20f, .96f, .94f);
                    bottomText.resizeTextForBestFit = true;
                    bottomText.resizeTextMinSize = 9;
                    bottomText.resizeTextMaxSize = 31;
                    nextImages.Add(bottom.GetComponent<Image>());
                    nextLabels.Add(bottomText);
                    nextLocks.Add(CreateLockIcon(bottom, new Vector2(.13f, .57f), 13));
                }

                var top = AddQueueTile("Front " + i, lo, hi, 0);
                top.gameObject.AddComponent<CanvasGroup>();
                var btn = top.gameObject.AddComponent<Button>();
                top.GetComponent<Image>().raycastTarget = true;
                btn.targetGraphic = raisedTiles[top.GetComponent<Image>()].Face;
                btn.transition = Selectable.Transition.ColorTint;
                var colors = btn.colors;
                colors.highlightedColor = Color.white;
                colors.pressedColor = new Color(.64f,.78f,.83f,1);
                colors.selectedColor = Color.white;
                btn.colors = colors;
                int captured = i;
                btn.onClick.AddListener(() =>
                {
                    game.Audio.Play(FlowAudio.Cue.Tap);
                    game.SelectQueueColumn(captured);
                });
                var frontText = AddText(top, "Queue Block", "", 38, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
                Place(frontText.rectTransform, .13f, .19f, .92f, .90f);
                frontText.resizeTextForBestFit = true;
                frontText.resizeTextMinSize = 10;
                frontText.resizeTextMaxSize = 38;
                queueImages.Add(top.GetComponent<Image>());
                queueLabels.Add(frontText);
                frontLocks.Add(CreateLockIcon(top, new Vector2(.12f, .8f), 23));
            }
        }

        private LockIcon CreateLockIcon(Transform parent, Vector2 anchor, float size)
        {
            var icon = new LockIcon { Root = NewRect("Padlock", parent) };
            icon.Root.anchorMin = icon.Root.anchorMax = anchor;
            icon.Root.sizeDelta = new Vector2(size, size);
            icon.Opacity = icon.Root.gameObject.AddComponent<CanvasGroup>();
            icon.Opacity.blocksRaycasts = false;
            icon.Left = NewRect("Left half", icon.Root);
            icon.Right = NewRect("Right half", icon.Root);
            Place(icon.Left, 0, 0, .5f, 1);
            Place(icon.Right, .5f, 0, 1, 1);
            var gold = FromHex("FFD164");
            var shadow = FromHex("3B2831");
            AddImageBox(icon.Left, "Body", 0, .06f, 1, .67f, gold);
            AddImageBox(icon.Right, "Body", 0, .06f, 1, .67f, gold);
            AddImageBox(icon.Left, "Shackle side", .36f, .61f, .59f, .93f, gold);
            AddImageBox(icon.Right, "Shackle side", .41f, .61f, .64f, .93f, gold);
            AddImageBox(icon.Left, "Shackle top", .36f, .85f, 1, 1, gold);
            AddImageBox(icon.Right, "Shackle top", 0, .85f, .64f, 1, gold);
            AddImageBox(icon.Left, "Keyway", .84f, .23f, 1, .45f, shadow);
            AddImageBox(icon.Right, "Keyway", 0, .23f, .16f, .45f, shadow);
            return icon;
        }

        public void AnimateUnlockedBlocks(int previousKeys)
        {
            game.Audio.Play(FlowAudio.Cue.Unlock);
            int keys = game.Board.KeysObtained;
            for (int column = 0; column < game.Queue.Columns; column++)
                for (int depth = 0; game.Queue.Peek(column, depth) is QueuePiece piece; depth++)
                {
                    if (!piece.IsLocked(previousKeys) || piece.IsLocked(keys)) continue;
                    var source = depth == 0 ? frontLocks[column] : nextLocks[column];
                    var effect = CreateLockIcon(slimeLayer, new Vector2(.5f, .5f), 32);
                    effect.Root.anchoredPosition = OnCanvas(source.Root);
                    breakingLocks.Add(effect);
                }
        }

        private RectTransform AddQueueTile(string name, float left, float right, int row)
        {
            float bottom = 1f - (row + 1) * QueueRowPitch + (QueueRowPitch - QueueRowHeight) * .5f;
            var tile = AddSquareTile(queueContainer, name, left, bottom, right, bottom + QueueRowHeight);
            AddTileLayers(tile, false);

            var ice = AddImageBox(tile, "Frozen shell", .035f, .08f, .965f, .97f, new Color(.63f, .89f, 1f, .62f));
            AddImageBox(ice, "Frost top", .07f, .81f, .93f, .96f, new Color(.92f, .98f, 1f, .83f));
            AddIcon(ice, "ice-crack", .02f, .08f, .98f, .96f).color = new Color(.95f, .99f, 1f, .61f);
            AddIcon(ice, "snowflake", .14f, .32f, .48f, .68f).color = FromHex("225C83");
            var layers = AddText(ice, "Ice layers", "", 20, FontStyle.Bold, FromHex("225C83"), TextAnchor.MiddleCenter);
            Place(layers.rectTransform, .49f, .28f, .89f, .72f);
            layers.resizeTextForBestFit = true;
            layers.resizeTextMinSize = 8;
            layers.resizeTextMaxSize = 20;
            ice.gameObject.SetActive(false);
            var tileImage = tile.GetComponent<Image>();
            iceOverlays.Add(tileImage, (ice, layers));
            var swap = NewRect("Color Swap", tile);
            Place(swap, .355f, .035f, .645f, .355f);
            AddIcon(swap, "swap-arrow", 0f, 0f, 1f, 1f).color = FromHex("E42C38");
            var greenArrow = AddIcon(swap, "swap-arrow", 0f, 0f, 1f, 1f);
            greenArrow.color = FromHex("20A64A");
            greenArrow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 180f);
            swap.gameObject.SetActive(false);
            swapIcons.Add(tileImage, swap);
            return tile;
        }

        private void UpdateQueueCard(Image bg, Text label, QueuePiece piece)
        {
            Color face = panel;
            if (piece != null)
                face = piece.Kind == "HiddenQueueBlockDef" ? FromHex("A07BCD") : PieceColour(piece);
            TintTile(bg, face);
            var ice = iceOverlays[bg];
            bool frozen = piece != null && piece.IsFrozen;
            ice.Layer.gameObject.SetActive(frozen);
            if (frozen) ice.Count.text = piece.FreezeLeft.ToString();
            label.text = piece == null || frozen ? "" : piece.Kind == "HiddenQueueBlockDef" ? "?" : piece.UnitsLeft.ToString();
            label.color = ReadableOn(face);

            var swap = swapIcons[bg];
            swap.gameObject.SetActive(piece?.Kind == "ColorSwapQueueBlockDef");
        }

        private void EnsureTraySlots()
        {
            if (trayImages.Count == 8) return;
            foreach (var tile in trayImages) raisedTiles.Remove(tile);
            DestroyChildren(trayContainer);
            trayImages.Clear(); trayTexts.Clear();
            for (int i = 0; i < 8; i++)
            {
                float lo = i / 8f + .004f;
                float hi = (i + 1) / 8f - .004f;
                var slot = AddSquareTile(trayContainer, "Tray " + i, lo, .04f, hi, .96f);
                AddTileLayers(slot, true);
                var label = AddText(slot, "Slot Label", "", 15, FontStyle.Bold, titleColor, TextAnchor.MiddleCenter);
                Stretch(label.rectTransform);
                trayImages.Add(slot.GetComponent<Image>());
                trayTexts.Add(label);
            }
        }

        private void ShowTray()
        {
            EnsureTraySlots();
            for (int i = 0; i < trayImages.Count; i++)
            {
                var image = trayImages[i];
                var text = trayTexts[i];
                bool present = i < game.TrayCapacity;
                image.gameObject.SetActive(present);
                if (!present) continue;
                float width = 1f / Mathf.Max(5, game.TrayCapacity);
                float left = (1 - width * game.TrayCapacity) * .5f + width * i;
                Place((RectTransform)image.transform.parent, left + .008f, .04f, left + width - .008f, .96f);
                TintTile(image, card);
                var p = i < game.Tray.Count ? game.Tray[i] : null;
                if (p == null || float.IsPositiveInfinity(p.NextBiteAt))
                {
                    text.text = p == null ? "+" : "...";
                    text.color = secondary;
                }
                else
                {
                    text.color = secondary;
                    text.text = "";
                    if (!slimes.TryGetValue(p, out var slime))
                    {
                        slime = new TraySlime
                        {
                            Piece = p,
                            HiddenInFlight = p.Kind == "HiddenQueueBlockDef"
                        };
                        slime.Tile = AddImage(slimeLayer, "Tray color block", Color.white);
                        slime.Root = slime.Tile.rectTransform;
                        slime.Root.anchorMin = slime.Root.anchorMax = new Vector2(.5f, .5f);
                        AddTileLayers(slime.Root, false);
                        slime.Hatch = AddImageBox(slime.Root, "Courier hatch", .23f, .78f, .77f, 1.02f, FromHex("493343"));
                        slime.HatchLid = AddImageBox(slime.Hatch, "Hatch lid", .04f, .08f, .96f, .96f, FromHex("E8C4AA"));
                        slime.HatchLid.pivot = new Vector2(.5f, 1f);
                        slime.HatchLid.offsetMin = slime.HatchLid.offsetMax = Vector2.zero;
                        AddImageBox(slime.HatchLid, "Hatch handle", .34f, .10f, .66f, .26f, FromHex("916451"));
                        slime.Hatch.gameObject.SetActive(false);
                        slime.PickButton = slime.Root.gameObject.AddComponent<Button>();
                        slime.PickButton.transition = Selectable.Transition.None;
                        slime.PickButton.onClick.AddListener(() => game.SelectSweetPickBlock(p));
                        slime.PickOutline = slime.Root.gameObject.AddComponent<Outline>();
                        slime.PickOutline.effectColor = FromHex("FFE36D");
                        slime.PickOutline.effectDistance = new Vector2(3f, 3f);
                        slime.Count = AddText(slime.Root, "Units", "", 34, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
                        Place(slime.Count.rectTransform, .08f, .16f, .92f, .96f);
                        slime.Count.resizeTextForBestFit = true;
                        slime.Count.resizeTextMinSize = 9;
                        slime.Count.resizeTextMaxSize = 34;
                        slimes.Add(p, slime);
                    }
                    if (slime.Exit == 0f && slime.Slot >= 0 && slime.Slot != i &&
                        slime.Arrival >= FlowGame.SlimeArrivalDuration)
                    {
                        slime.ShiftFrom = slime.Root.anchoredPosition;
                        slime.Shift = 0f;
                    }
                    slime.Slot = i;
                    slime.Target = OnCanvas(image.rectTransform);
                    var slotRect = ((RectTransform)image.transform.parent).rect;
                    float size = Mathf.Min(slotRect.width * .88f, slotRect.height * .92f);
                    slime.Root.sizeDelta = Vector2.one * size;
                    if (slime.Arrival >= FlowGame.SlimeArrivalDuration && slime.Shift >= TrayShiftDuration &&
                        slime.Exit == 0f) slime.Root.anchoredPosition = slime.Target;
                    RefreshTrayBlock(slime);
                }
            }
        }

        internal bool IsTrayBlockLanded(QueuePiece piece) =>
            slimes.TryGetValue(piece, out var slime) && slime.Arrival >= FlowGame.SlimeArrivalDuration;

        private void RefreshTrayBlock(TraySlime slime)
        {
            Color face = TintTile(slime.Tile, slime.HiddenInFlight ? FromHex("A07BCD") : PieceColour(slime.Piece));
            slime.Count.text = slime.HiddenInFlight ? "?" : slime.Piece.UnitsLeft.ToString();
            slime.Count.color = ReadableOn(face);
            bool selectable = game.IsChoosingSweetPick && game.CanSelectSweetPickBlock(slime.Piece);
            slime.Tile.raycastTarget = selectable;
            slime.PickButton.interactable = selectable;
            slime.PickOutline.enabled = selectable;
        }

        private Color DisplayColor(int colorId) => displayPalette == null ? card :
            displayPalette[Mathf.Clamp(colorId, 0, displayPalette.Length - 1)];

        private Color PieceColour(QueuePiece piece)
        {
            if (piece.Kind == "RocketQueueBlockDef") return FromHex("F69B57");
            return DisplayColor(piece.ColorId);
        }

        private Vector2 OnCanvas(RectTransform rect)
        {
            return slimeLayer.InverseTransformPoint(rect.TransformPoint(rect.rect.center));
        }

        public void AnimateSlimeSelection(QueuePiece piece, int column)
        {
            Canvas.ForceUpdateCanvases();
            ShowTray();
            if (!slimes.TryGetValue(piece, out var slime)) return;
            slime.From = OnCanvas(queueImages[column].rectTransform);
            slime.Root.anchoredPosition = slime.From;
            slime.Arrival = 0;
            game.Audio.Play(FlowAudio.Cue.Jump);
        }

        internal bool CanRouteToTile(PixelCell cell)
        {
            courierRoutes ??= new FlowCourierRoutes(board.Width, board.Height, HasVisibleTile);
            return courierRoutes.CanReach(cell.X, cell.Y);
        }

        internal bool TryDispatchCourier(QueuePiece piece, PixelCell cell)
        {
            if (!slimes.TryGetValue(piece, out var slime)) return false;

            Delivery delivery;
            if (availableRunners.Count > 0) delivery = availableRunners.Pop();
            else
            {
                var runner = new FlowSlimeView(slimeLayer, font, "Slime courier", false);
                runner.Root.anchorMin = runner.Root.anchorMax = new Vector2(.5f, .5f);
                var cargo = AddImage(runner.Root, "Carried pixel", Color.white, false);
                Place(cargo.rectTransform, .34f, .58f, .86f, 1f);
                delivery = new Delivery { Runner = runner, Cargo = cargo };
            }

            if (!courierRoutes.TryBuild(cell.X, cell.Y, delivery.Path))
            {
                RecycleDelivery(delivery);
                return false;
            }
            // Stop on the free neighbor and lift the pixel from its edge.
            delivery.Path.RemoveAt(delivery.Path.Count - 1);
            delivery.PickedUp = false;
            delivery.IsRocket = piece.Kind == "RocketQueueBlockDef";
            delivery.Cell = cell;
            var trayTop = slimeLayer.InverseTransformPoint(trayPanel.TransformPoint(new Vector3(0f, trayPanel.rect.yMax)));
            delivery.Start = OnCanvas(slime.Hatch);
            delivery.LaunchLanding = new Vector2(delivery.Start.x, Mathf.Max(trayTop.y + 20f, delivery.Start.y + 12f));
            float holdOpen = piece.UnitsLeft <= 1
                ? CourierLaunchDuration
                : Mathf.Max(CourierLaunchDuration, FlowGame.SlimeSpawnInterval + .04f);
            slime.HatchUntil = animationTime + holdOpen;
            slime.Hatch.gameObject.SetActive(true);
            delivery.Time = 0f;
            delivery.Runner.Root.anchoredPosition = delivery.Start;
            float tileSize = boardImage.rectTransform.rect.width / board.Width;
            delivery.Runner.Root.sizeDelta = Vector2.one * Mathf.Clamp(tileSize * 1.35f, 24f, 38f);
            delivery.Runner.Root.localScale = Vector3.one;
            delivery.Runner.Root.SetAsLastSibling();
            delivery.Runner.SetColor(PieceColour(piece));
            delivery.Runner.Root.gameObject.SetActive(true);
            delivery.Cargo.color = DisplayColor(cell.ColorId);
            delivery.Cargo.gameObject.SetActive(false);
            deliveries.Add(delivery);
            return true;
        }

        private Vector2 CellOnCanvas(int x, int y)
        {
            var rect = boardImage.rectTransform.rect;
            var local = new Vector3(rect.xMin + (x + .5f) / board.Width * rect.width,
                rect.yMax - (y + .5f) / board.Height * rect.height, 0f);
            return slimeLayer.InverseTransformPoint(boardImage.rectTransform.TransformPoint(local));
        }

        public void AnimateUfo(Action swapFronts)
        {
            for (int column = 0; column < queueImages.Count; column++)
            {
                if (game.Queue.Peek(column) == null) continue;
                var card = queueImages[column].rectTransform;
                var icon = AddIcon(card.parent, "ufo", .25f, .75f, .75f, 1.25f);
                icon.color = FromHex("8A32D6");
                var outline = icon.gameObject.AddComponent<Outline>();
                outline.effectColor = FromHex("FFF5BD");
                var block = game.Queue.CanSwapFront(column) ? card.GetComponent<CanvasGroup>() : null;
                ufoFlights.Add((icon.rectTransform, card, block));
            }
            ufoSwap = swapFronts;
            ufoTime = 0f;
            TickUfo(0f);
        }

        private void TickUfo(float deltaTime)
        {
            if (!IsUfoAnimating) return;
            ufoTime += deltaTime / UfoDuration;
            float t = Mathf.Clamp01(ufoTime);
            if (t >= UfoSwapTime && ufoSwap != null)
            {
                var swap = ufoSwap;
                ufoSwap = null;
                swap();
            }

            float pickUp = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.18f, UfoSwapTime, t));
            float putDown = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(UfoSwapTime, .83f, t));
            foreach (var flight in ufoFlights)
            {
                float lift = (pickUp - putDown) * flight.Card.rect.height * .68f;
                float flyIn = 1f - Mathf.InverseLerp(0f, .18f, t);
                float flyOut = Mathf.InverseLerp(.83f, 1f, t);
                flight.Icon.anchoredPosition = new Vector2(32f * (flyOut - flyIn), lift + 28f * (flyIn + flyOut));
                flight.Icon.localScale = Vector3.one * (1f - .4f * (flyIn + flyOut));
                if (flight.Block == null) continue;
                flight.Card.anchoredPosition = Vector2.up * lift;
                float reveal = Mathf.Abs(t - UfoSwapTime) / .085f;
                flight.Block.alpha = Mathf.Clamp01(reveal);
            }
            if (t >= 1f) ClearUfo();
        }

        private void ClearUfo()
        {
            foreach (var flight in ufoFlights)
            {
                if (flight.Block != null)
                {
                    flight.Card.anchoredPosition = Vector2.zero;
                    flight.Block.alpha = 1f;
                }
                UnityEngine.Object.Destroy(flight.Icon.gameObject);
            }
            ufoFlights.Clear();
            ufoSwap = null;
        }

        public void TickSlimeAnimations(float deltaTime)
        {
            TickUfo(deltaTime);
            TickDeliveries(deltaTime);
            for (int i = breakingLocks.Count - 1; i >= 0; i--)
            {
                var effect = breakingLocks[i];
                effect.Age += deltaTime;
                float t = Mathf.Clamp01(effect.Age / .46f);
                effect.Left.anchoredPosition = new Vector2(-30 * t, 14 * t - 30 * t * t);
                effect.Right.anchoredPosition = new Vector2(30 * t, 14 * t - 30 * t * t);
                effect.Left.localRotation = Quaternion.Euler(0, 0, 65 * t);
                effect.Right.localRotation = Quaternion.Euler(0, 0, -65 * t);
                effect.Opacity.alpha = 1 - t;
                if (t < 1) continue;
                UnityEngine.Object.Destroy(effect.Root.gameObject);
                breakingLocks.RemoveAt(i);
            }
            animationTime += deltaTime;
            retiredSlimes.Clear();
            bool revealed = false;
            foreach (var slime in slimes.Values)
            {
                if (slime.Hatch.gameObject.activeSelf)
                {
                    bool holdOpen = animationTime < slime.HatchUntil;
                    float duration = holdOpen ? HatchOpeningDuration : HatchClosingDuration;
                    slime.HatchOpenAmount = Mathf.MoveTowards(slime.HatchOpenAmount, holdOpen ? 1f : 0f, deltaTime / duration);
                    float lidHeight = Mathf.Lerp(1f, -.72f, slime.HatchOpenAmount);
                    slime.HatchLid.localScale = new Vector3(1f, lidHeight, 1f);
                    if (!holdOpen && slime.HatchOpenAmount <= 0f) slime.Hatch.gameObject.SetActive(false);
                }
                if (slime.Arrival < FlowGame.SlimeArrivalDuration)
                {
                    slime.Arrival += deltaTime;
                    float t = Mathf.Clamp01(slime.Arrival / FlowGame.SlimeArrivalDuration);
                    float ease = t * t * (3 - 2 * t);
                    slime.Root.anchoredPosition = Vector2.Lerp(slime.From, slime.Target, ease) + Vector2.up * Mathf.Sin(t * Mathf.PI) * 70;
                    if (t >= 1) game.Audio.Play(FlowAudio.Cue.Land);
                    if (t >= 1 && slime.HiddenInFlight)
                    {
                        slime.HiddenInFlight = false;
                        RefreshTrayBlock(slime);
                        revealed = true;
                    }
                }
                if (slime.Shift < TrayShiftDuration)
                {
                    slime.Shift += deltaTime;
                    float t = Mathf.Clamp01(slime.Shift / TrayShiftDuration);
                    float hop = 4f * t * (1f - t) * slime.Root.rect.height * .32f;
                    slime.Root.anchoredPosition = Vector2.Lerp(slime.ShiftFrom, slime.Target, t) + Vector2.up * hop;
                }
                if (slime.Piece.UnitsLeft <= 0)
                {
                    if (slime.Arrival >= FlowGame.SlimeArrivalDuration && !slime.Hatch.gameObject.activeSelf)
                        TickTrayExit(slime, deltaTime);
                    if (slime.Exit >= TrayExitDuration) retiredSlimes.Add(slime.Piece);
                }
            }
            if (retiredSlimes.Count > 0)
            {
                foreach (var piece in retiredSlimes)
                {
                    DestroyTraySlime(slimes[piece]);
                    slimes.Remove(piece);
                }
                game.ReleaseFinishedTraySlots(retiredSlimes);
                UpdateAll();
            }
            else if (revealed) ShowTray();
        }

        private void TickTrayExit(TraySlime slime, float deltaTime)
        {
            if (slime.Exit == 0f)
            {
                slime.ExitFrom = slime.Root.anchoredPosition;
                slime.Shift = TrayShiftDuration;
                game.Audio.Play(FlowAudio.Cue.Finish);
            }
            if (slime.Exit < TrayExitJumpDuration && slime.Exit + deltaTime >= TrayExitJumpDuration)
                game.Audio.Play(FlowAudio.Cue.Land);
            slime.Exit = Mathf.Min(TrayExitDuration, slime.Exit + deltaTime);
            float t = Mathf.Clamp01(slime.Exit / TrayExitJumpDuration);
            float hop = 4f * t * (1f - t) * slime.Root.rect.height * .75f;
            slime.Root.anchoredPosition = Vector2.Lerp(slime.ExitFrom, slime.Target, t) + Vector2.up * hop;
            if (slime.Exit >= TrayExitDuration) slime.Root.gameObject.SetActive(false);
        }

        private void TickDeliveries(float deltaTime)
        {
            for (int i = 0; i < deliveries.Count;)
            {
                var delivery = deliveries[i];
                delivery.Time += deltaTime;
                if (delivery.Time < CourierLaunchDuration)
                {
                    float launch = delivery.Time / CourierLaunchDuration;
                    float arc = 4f * launch * (1f - launch) * 12f;
                    delivery.Runner.Root.anchoredPosition =
                        Vector2.Lerp(delivery.Start, delivery.LaunchLanding, launch) + Vector2.up * arc;
                    i++;
                    continue;
                }
                float distance = (delivery.Time - CourierLaunchDuration) * PickupRunSpeed;
                var path = delivery.Path;
                Vector2 entry = CellOnCanvas(path[0].X, path[0].Y);
                Vector2 position = delivery.LaunchLanding;
                bool returning = MoveAlong(ref position, new Vector2(entry.x, position.y), ref distance);
                for (int step = 0; returning && step < path.Count; step++)
                    returning = MoveAlong(ref position, CellOnCanvas(path[step].X, path[step].Y), ref distance);

                float hop = 0f;
                if (returning)
                {
                    distance *= ReturnRunSpeed / PickupRunSpeed;
                    bool outside = true;
                    for (int step = path.Count - 2; outside && step >= 0; step--)
                        outside = MoveAlong(ref position, CellOnCanvas(path[step].X, path[step].Y), ref distance);
                    if (outside) position = FollowCaveRoute(entry, distance / ReturnRunSpeed, out hop);
                }

                delivery.Runner.Root.anchoredPosition = position;

                if (returning && !delivery.PickedUp)
                {
                    delivery.PickedUp = true;
                    courierRoutes = null;
                    game.CompleteCourierPickup(delivery.Cell, delivery.IsRocket);
                    delivery.Cargo.gameObject.SetActive(true);
                    game.Audio.Play(delivery.IsRocket
                        ? FlowAudio.Cue.Rocket : FlowAudio.Cue.Eat);
                }

                if (hop < 1f)
                {
                    i++;
                    continue;
                }

                RecycleDelivery(delivery);
                deliveries.RemoveAt(i);
            }
        }

        private static bool MoveAlong(ref Vector2 from, Vector2 to, ref float remaining)
        {
            float length = Vector2.Distance(from, to);
            if (remaining < length)
            {
                from = Vector2.MoveTowards(from, to, remaining);
                return false;
            }
            from = to;
            remaining -= length;
            return true;
        }

        private Vector2 FollowCaveRoute(Vector2 tile, float elapsed, out float hop)
        {
            var frame = (RectTransform)boardFrame.transform;
            var rect = frame.rect;
            var frameCenter = OnCanvas(frame);
            var cave = OnCanvas(slimeCave);
            float side = tile.x <= frameCenter.x ? -1f : 1f;
            float edge = side < 0f ? rect.xMin : rect.xMax;
            var border = slimeLayer.InverseTransformPoint(frame.TransformPoint(new Vector3(edge, rect.center.y)));
            float laneX = border.x + side * 9f;
            var corner = new Vector2(laneX, cave.y);
            var hopStart = new Vector2(cave.x + side * slimeCave.rect.width * .42f, cave.y);
            float distance = elapsed * ReturnRunSpeed;
            float towardEdge = Mathf.Abs(laneX - tile.x);
            float downFrame = Mathf.Abs(corner.y - tile.y);
            float towardCave = Mathf.Abs(hopStart.x - corner.x);

            hop = 0f;
            if (distance < towardEdge) return Vector2.MoveTowards(tile, new Vector2(laneX, tile.y), distance);
            distance -= towardEdge;
            if (distance < downFrame) return Vector2.MoveTowards(new Vector2(laneX, tile.y), corner, distance);
            distance -= downFrame;
            if (distance < towardCave) return Vector2.MoveTowards(corner, hopStart, distance);

            hop = Mathf.Clamp01((distance - towardCave) / (ReturnRunSpeed * CaveHopDuration));
            float jumpHeight = Mathf.Min(23f, slimeCave.rect.height * .6f);
            return Vector2.Lerp(hopStart, cave, hop) + Vector2.up * (4f * hop * (1f - hop) * jumpHeight);
        }

        private void RecycleDelivery(Delivery delivery)
        {
            delivery.Runner.Root.gameObject.SetActive(false);
            delivery.Cell = null;
            availableRunners.Push(delivery);
        }

        private void DestroyTraySlime(TraySlime slime)
        {
            raisedTiles.Remove(slime.Tile);
            UnityEngine.Object.Destroy(slime.Root.gameObject);
        }

        public void ResetSlimeAnimations()
        {
            ClearUfo();
            foreach (var delivery in deliveries) RecycleDelivery(delivery);
            deliveries.Clear();
            courierRoutes = null;
            foreach (var effect in breakingLocks) UnityEngine.Object.Destroy(effect.Root.gameObject);
            breakingLocks.Clear();
            foreach (var slime in slimes.Values) DestroyTraySlime(slime);
            slimes.Clear();
        }

        private RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private RectTransform AddImageBox(Transform parent, string name, float x0, float y0, float x1, float y1, Color c)
        {
            var image = AddImage(parent, name, c);
            Place(image.rectTransform, x0, y0, x1, y1);
            return image.rectTransform;
        }

        private Image AddImage(Transform parent, string name, Color c, bool useRounded = true)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = c;
            image.raycastTarget = false;
            if (useRounded)
            {
                image.sprite = rounded;
                image.type = Image.Type.Sliced;
            }
            return image;
        }

        private Text AddText(Transform parent, string name, string value, int size, FontStyle style, Color color, TextAnchor alignment)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            text.font = font;
            text.text = value;
            text.fontSize = size;
            text.fontStyle = style;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.raycastTarget = false;
            return text;
        }

        private InputField AddLevelInput(Transform toolbar)
        {
            var box = AddImageBox(toolbar, "Level Number Field", .045f, .075f, .65f, .465f, card);
            var image = box.GetComponent<Image>();
            image.raycastTarget = true;
            var value = AddText(box, "Entered Level", "", 18, FontStyle.Bold, titleColor, TextAnchor.MiddleCenter);
            Place(value.rectTransform, .06f, 0, .94f, 1);
            var placeholder = AddText(box, "Level Placeholder", "LEVEL #", 15, FontStyle.Normal, secondary,
                TextAnchor.MiddleCenter);
            Stretch(placeholder.rectTransform);
            var input = box.gameObject.AddComponent<InputField>();
            input.targetGraphic = image;
            input.textComponent = value;
            input.placeholder = placeholder;
            input.contentType = InputField.ContentType.IntegerNumber;
            return input;
        }

        private void PlayEnteredLevel()
        {
            int maxLevel = FlowLevelRepository.MaxLevel;
            if (!int.TryParse(levelInput.text, out int number) || number < 1 || number > maxLevel)
            {
                homeFeedback.text = "Enter a level from 1 to " + maxLevel + ".";
                levelInput.Select();
                levelInput.ActivateInputField();
                return;
            }
            game.Open(number);
        }

        private Text AddButton(Transform parent, string label, float x0, float y0, float x1, float y1, Action pressed, Color? tone = null)
        {
            var image = AddImage(parent, "Button " + label, tone ?? FromHex("F8BF87"));
            Place(image.rectTransform, x0, y0, x1, y1);
            image.raycastTarget = true;
            var depth = image.gameObject.AddComponent<Shadow>();
            depth.effectColor = Color.Lerp(image.color, FromHex("422C31"), .58f);
            depth.effectDistance = new Vector2(0f, -5f);
            var gloss = AddImage(image.transform, "Top highlight", new Color(1f, 1f, 1f, .31f));
            Place(gloss.rectTransform, .12f, .81f, .88f, .94f);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(.76f, .76f, .76f);
            colors.selectedColor = new Color(.94f, .94f, .94f);
            colors.disabledColor = new Color(.77f, .77f, .77f);
            colors.fadeDuration = .08f;
            button.colors = colors;
            button.onClick.AddListener(() =>
            {
                game.Audio.Play(FlowAudio.Cue.Tap);
                pressed?.Invoke();
            });
            var text = AddText(image.transform, "Button Text", label, 17, FontStyle.Bold, ReadableOn(image.color), TextAnchor.MiddleCenter);
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 10;
            text.resizeTextMaxSize = 17;
            Place(text.rectTransform, .045f, .04f, .955f, .96f);
            return text;
        }

        private static void Place(RectTransform rt, float x0, float y0, float x1, float y1)
        {
            rt.anchorMin = new Vector2(x0, y0);
            rt.anchorMax = new Vector2(x1, y1);
            rt.pivot = new Vector2(.5f, .5f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
        private static void Stretch(RectTransform rt) => Place(rt, 0, 0, 1, 1);
        private static void DestroyChildren(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
                UnityEngine.Object.Destroy(t.GetChild(i).gameObject);
        }
        private static Color ReadableOn(Color bg)
        {
            Color linear = bg.linear;
            float luminance = linear.r * .2126f + linear.g * .7152f + linear.b * .0722f;
            return luminance > .22f ? FromHex("30283A") : Color.white;
        }
        private Texture2D BuildWoodBackground()
        {
            const int width = 240;
            const int height = 128;
            var pixels = new Color32[width * height];
            var bands = new[] { 0, 33, 69, 101, 143, 177, 212, width };
            var light = FromHex("FFD8B5");
            var dark = FromHex("DA9C76");
            for (int band = 0; band < bands.Length - 1; band++)
            {
                int start = bands[band];
                int end = bands[band + 1];
                for (int x = start; x < end; x++)
                {
                    float edge = Mathf.Min(x - start, end - 1 - x);
                    float seam = Mathf.Clamp01(1f - edge / 3f);
                    for (int y = 0; y < height; y++)
                    {
                        float grain = Mathf.PerlinNoise(x * .31f, y * .021f);
                        float longGrain = Mathf.PerlinNoise(x * .115f, y * .008f);
                        var shade = Color.Lerp(background, light, .12f + longGrain * .62f);
                        pixels[y * width + x] = Color.Lerp(shade, dark, seam * .32f + grain * .15f);
                    }
                }
            }

            var texture = new Texture2D(width, height, TextureFormat.RGB24, false)
            {
                name = "Flow peach wood",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static Color FromHex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var value);
            return value;
        }
        private static Font GetFont()
        {
            try
            {
                var builtin = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (builtin != null) return builtin;
            }
            catch { /* Older versions of Unity use a different built-in font. */ }
            try
            {
                var builtin = Resources.GetBuiltinResource<Font>("Arial.ttf");
                if (builtin != null) return builtin;
            }
            catch { }
            return Font.CreateDynamicFontFromOSFont("Arial", 16);
        }
        private static Sprite BuildRoundedSprite()
        {
            const int w = 64;
            const int radius = 14;
            var tex = new Texture2D(w, w, TextureFormat.RGBA32, false);
            var pix = new Color32[w * w];
            for (int y = 0; y < w; y++)
                for (int x = 0; x < w; x++)
                {
                    float cx = Mathf.Clamp(x, radius, w - radius - 1);
                    float cy = Mathf.Clamp(y, radius, w - radius - 1);
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
                    pix[y * w + x] = new Color(1, 1, 1, Mathf.Clamp01(radius - dist + .5f));
                }
            tex.SetPixels32(pix);
            tex.Apply();
            tex.filterMode = FilterMode.Bilinear;
            return Sprite.Create(tex, new Rect(0, 0, w, w), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(16, 16, 16, 16));
        }
    }
}
