using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FLow
{
    // Generated uGUI: no purchased sprites, fonts, prefabs or assets are required.
    // Screen-space layout is a portrait prototype, with a responsive canvas scaler.
    public sealed partial class FlowUI
    {
        private readonly FlowGame game;
        private readonly Font font;
        private readonly Sprite rounded;
        private readonly Sprite roundButton;
        private readonly Sprite lacqueredButton;
        private readonly Sprite settingsIcon;
        private readonly Sprite closeIcon;
        private const float HomeSettingsWidth = .15f;
        private const float HomeHeaderBottom = .941f;
        private const float HomeHeaderTop = .989f;
        private const float HeaderCenter = (HomeHeaderBottom + HomeHeaderTop) * .5f;
        private const float SpeedLeft = .812f;
        private const float SpeedRight = .982f;
        private const float CounterWidth = .20f;
        private const float GoldLeft = (SpeedLeft + SpeedRight - CounterWidth) * .5f;
        private const float HeartLeft = GoldLeft - .02f - CounterWidth;
        private enum HomeTone { Blue, Violet, Orange, Lime, White }
        private readonly Sprite[] homeSkins = new Sprite[5];
        private readonly Image homeSky;
        private RectTransform slimeCollection;
        private readonly Button[] slimeActions = new Button[FlowGame.SlimeSpeciesCount];
        private Text slimeFeedback;
        private readonly List<FlowSlimeView> collectionSlimes = new List<FlowSlimeView>();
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
        private readonly Sprite[] popupArt = new Sprite[2];
        private enum PopupFace { Replay, Home }
        private readonly Sprite[] settingsArt = new Sprite[3];
        private Action refreshSettings;

        private readonly Text homeGold;
        private readonly RectTransform homeGoldSlot;
        private readonly RectTransform gameGoldSlot;
        private readonly RectTransform winGoldSlot;
        private readonly RectTransform heartGoldSlot;
        private RectTransform speedGoldSlot;
        private readonly Text homeHearts;
        private readonly Text heartRefillStatus;
        private readonly RectTransform heartShop;
        private readonly Text heartSummary;
        private readonly Text heartFeedback;
        private readonly Button buyHeart;
        private readonly Button watchHeartAd;
        private readonly Text gameGold;
        private Button buySpeed2;
        private Text speedTimer;
        private int lastSpeedTier;
        private int lastPaidSeconds = -1, lastDoubleSeconds = -1;
        private readonly Text homeFeedback;
        private readonly Text speedLabel;
        private GameObject speedButton;
        private Image speedButtonFace;
        private GameObject speedUnlimitedFx;
        private RectTransform speedMenu;
        private Text speedFeedback;
        private readonly Text[] speedOptions = new Text[3];
        private readonly Button[] speedAds = new Button[3];
        private readonly Button[] speedActions = new Button[3];
        private readonly Text[] speedSelected = new Text[3];
        private readonly Text trayKeyCount;
        private readonly RectTransform trayKeyBadge;
        private readonly RectTransform trayPanel;
        private readonly RectTransform queueContainer;
        private readonly RectTransform trayContainer;
        private readonly RawImage boardImage;
        private readonly RectTransform boardGrid;
        private readonly AspectRatioFitter boardFrame;
        private readonly RectTransform keyMarkers;
        private readonly RectTransform cookieMarkers;
        private readonly List<(Text Label, int Threshold, bool Obstacle, bool RocketHits)> areaCounters =
            new List<(Text, int, bool, bool)>();
        private readonly List<(Text Label, BigBoardBlock Block)> bigCounters = new List<(Text, BigBoardBlock)>();
        private readonly RectTransform outcomeOverlay;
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
        private const float CaveTop = .477f;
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
        private const float PickupLiftDuration = .16f;
        private const float HatchOpeningDuration = .045f;
        private const float HatchClosingDuration = .07f;
        public bool IsUfoAnimating => cosmicLayer != null && cosmicLayer.gameObject.activeSelf;
        private const float TrayShiftDuration = .27f / FlowGame.BlockMoveSpeedMultiplier;
        private const float TrayExitJumpDuration = .37f / FlowGame.BlockMoveSpeedMultiplier;
        private const float TrayExitDuration = .47f / FlowGame.BlockMoveSpeedMultiplier;
        private sealed class TraySlime
        {
            public QueuePiece Piece;
            public RectTransform Root;
            public Image Tile;
            public Text Count;
            public RectTransform Hatch;
            public RectTransform HatchLid;
            public float HatchUntil;
            public float HatchOpenAmount;
            public Vector2 From;
            public Vector2 ArrivalTarget;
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
                if (IsSlamming || IsUfoAnimating || deliveries.Count > 0) return true;
                foreach (float elapsed in queueRises.Values)
                    if (elapsed >= 0f) return true;
                foreach (var slime in slimes.Values)
                    if (slime.Arrival < FlowGame.SlimeArrivalDuration ||
                        slime.Shift < TrayShiftDuration || slime.Piece.UnitsLeft <= 0) return true;
                return false;
            }
        }

        private Texture2D boardTexture;
        private FlowBoard board;
        private const int TilePixels = 24;
        private const int TileFrontHeight = 6;
        private const int TileShadowDepth = 4;
        private const float AdBannerHeightPixels = 70f;
        private readonly Color background = FromHex("F2BB7A");
        private readonly Color panel = FromHex("FFF2D8");
        private readonly Color card = FromHex("F3DFC2");
        private readonly Color titleColor = FromHex("38243A");
        private readonly Color secondary = FromHex("684557");
        private readonly Color accent = FromHex("206D78");
        private Color[] displayPalette;

        // Median RGB in the central 81 x 81 pixels of each reference swatch.
        private static readonly Color32[] ReferenceColors =
        {
            new Color32(250,   1,   1, 255),
            new Color32(251,  98,   1, 255),
            new Color32(251, 249,   3, 255),
            new Color32(  4, 192,   2, 255),
            new Color32(  0, 230, 251, 255),
            new Color32(  0,   1, 251, 255),
            new Color32(138,   2, 250, 255)
        };

        private static int ReferenceSwatch(Color color)
        {
            Color.RGBToHSV(color, out float hue, out float saturation, out float value);
            if (saturation < .5f || value < .6f) return -1;

            // Leave intermediate hues (pink, lime, teal) in the level's own palette.
            float degrees = hue * 360f;
            if (degrees >= 345f || degrees < 12f) return 0; // Red
            if (degrees < 45f) return 1;                   // Orange
            if (degrees < 73f) return 2;                   // Yellow
            if (degrees >= 95f && degrees < 150f) return 3; // Green
            if (degrees >= 170f && degrees < 200f) return 4; // Cyan
            if (degrees >= 210f && degrees < 257f) return 5; // Blue
            if (degrees >= 257f && degrees < 290f) return 6; // Purple
            return -1;
        }

        private static float RgbDistanceSquared(Color a, Color b)
        {
            Color delta = a - b;
            return delta.r * delta.r + delta.g * delta.g + delta.b * delta.b;
        }

        private static Color[] BuildDisplayPalette(Color[] source)
        {
            var result = (Color[])source.Clone();
            var closest = new int[ReferenceColors.Length];
            Array.Fill(closest, -1);

            // Only the closest shade in each family takes the sample color.
            for (int id = 0; id < source.Length; id++)
            {
                int swatch = ReferenceSwatch(source[id]);
                if (swatch < 0) continue;

                int previous = closest[swatch];
                Color sample = ReferenceColors[swatch];
                if (previous < 0 || RgbDistanceSquared(source[id], sample) < RgbDistanceSquared(source[previous], sample))
                    closest[swatch] = id;
            }

            for (int swatch = 0; swatch < closest.Length; swatch++)
            {
                int id = closest[swatch];
                if (id < 0) continue;
                Color color = ReferenceColors[swatch];
                color.a = source[id].a;
                result[id] = color;
            }
            return result;
        }
        private readonly Color boardSurface = FromHex("F1E5D4");

        public bool IsPaused => gunConfirm != null || CardExitOpen || (rushExitPanel && rushExitPanel.gameObject.activeSelf) || TutorialOpen || IsSlamming || IsUfoAnimating || ShopBooster.HasValue || pauseOverlay.gameObject.activeSelf || leaveOverlay.gameObject.activeSelf ||
            (speedMenu != null && speedMenu.parent.gameObject.activeSelf);

        public FlowUI(FlowGame owner)
        {
            game = owner;
            font = GetFont();
            rounded = BuildRoundedSprite();
            roundButton = BuildRoundedSprite(31);
            lacqueredButton = BuildButtonSurface();
            settingsIcon = LoadFlowSprite("HomeSettings");
            closeIcon = LoadFlowSprite("Close");
            var skinSheet = Resources.Load<Texture2D>("Flow/HomeButtons");
            int skinWidth = skinSheet.width / homeSkins.Length;
            for (int i = 0; i < homeSkins.Length; i++)
            {
                var region = new Rect(i * skinWidth, 0, skinWidth, skinSheet.height);
                homeSkins[i] = Sprite.Create(skinSheet, region, new Vector2(.5f, .5f), 160f, 0,
                    SpriteMeshType.FullRect, new Vector4(62f, 0f, 62f, 0f));
            }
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
            homeSky = AddImage(root, "Home landscape", Color.white, false);
            var landscape = Resources.Load<Texture2D>("Flow/HomeLandscape");
            homeSky.sprite = Sprite.Create(landscape, new Rect(0, 0, landscape.width, landscape.height), new Vector2(.5f, .5f));
            var landscapeFit = homeSky.gameObject.AddComponent<AspectRatioFitter>();
            landscapeFit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            landscapeFit.aspectRatio = (float)landscape.width / landscape.height;
            contentArea = NewRect("Content above ad banner", root);

            home = NewRect("Home", contentArea);
            Stretch(home);
            homeCanvas = home.gameObject.AddComponent<CanvasGroup>();
            homeGold = AddGoldCounter(home);
            homeGoldSlot = (RectTransform)homeGold.transform.parent.parent;
            var homeGoldHit = AddImage(homeGold.transform.parent, "OpenHomeShop", Color.clear, false);
            Stretch(homeGoldHit.rectTransform);
            homeGoldHit.raycastTarget = true;
            var homeGoldBtn = homeGoldHit.gameObject.AddComponent<FlowPressButton>();
            homeGoldBtn.targetGraphic = homeGoldHit;
            homeGoldBtn.Visual = (RectTransform)homeGold.transform.parent;
            homeGoldBtn.onClick.AddListener(() => { game.Audio.Play(FlowAudio.Cue.Tap); OpenShopPopup(inGameplay: false); });
            var hearts = AddHeartCounter(home, "Heart counter", out homeHearts, out heartRefillStatus);
            var getHearts = AddImage(hearts, "Get hearts", Color.clear, false);
            Stretch(getHearts.rectTransform);
            getHearts.raycastTarget = true;
            var heartButton = getHearts.gameObject.AddComponent<FlowPressButton>();
            heartButton.targetGraphic = getHearts;
            heartButton.Visual = hearts;
            heartButton.onClick.AddListener(() => { game.Audio.Play(FlowAudio.Cue.Tap); OpenHeartShop(); });
            homeLevel = AddHomePlayButton(home);

            RectTransform picker = null;
            if (game.TestMode)
            {
                picker = AddImageBox(home, "Level Picker", .285f, .05f, .95f, .19f, FromHex("C9F8FF"));
                var foot = picker.gameObject.AddComponent<Shadow>();
                foot.effectColor = FromHex("34BFCB");
                foot.effectDistance = new Vector2(0f, -5f);
                AddHomeControl(picker, "Grant test gold", null, "+100K", .02f, .51f, .33f, .95f, HomeTone.Orange, () =>
                {
                    int before = game.Gold;
                    game.GrantTestGold();
                    FlyGold(picker, game.Gold - before);
                });
                AddHomeControl(picker, "QA Event Tester", null, "QA Events", .345f, .51f, .655f, .95f, HomeTone.Blue, OpenEventQaPanel);
                levelInput = AddLevelInput(picker);
                AddHomeControl(picker, "Go to level", null, "GO", .68f, .055f, .965f, .475f, HomeTone.Lime, PlayEnteredLevel);
                homeFeedback = AddText(home, "Level Input Feedback", "", 20, FontStyle.Bold, FromHex("12437F"), TextAnchor.MiddleCenter);
                Place(homeFeedback.rectTransform, .285f, .194f, .95f, .238f);
            }

            gameScreen = NewRect("In game", contentArea);
            Stretch(gameScreen);
            gameCanvas = gameScreen.gameObject.AddComponent<CanvasGroup>();
            levelText = AddText(gameScreen, "Level", "", 32, FontStyle.Bold, titleColor, TextAnchor.MiddleCenter);
            Place(levelText.rectTransform, .23f, .938f, .77f, .991f);
            gameGold = AddGoldCounter(gameScreen);
            gameGoldSlot = (RectTransform)gameGold.transform.parent.parent;
            var gameGoldHit = AddImage(gameGold.transform.parent, "OpenGameShop", Color.clear, false);
            Stretch(gameGoldHit.rectTransform);
            gameGoldHit.raycastTarget = true;
            var gameGoldBtn = gameGoldHit.gameObject.AddComponent<FlowPressButton>();
            gameGoldBtn.targetGraphic = gameGoldHit;
            gameGoldBtn.Visual = (RectTransform)gameGold.transform.parent;
            gameGoldBtn.onClick.AddListener(() => { game.Audio.Play(FlowAudio.Cue.Tap); OpenShopPopup(inGameplay: true); });
            // Popups move the counter into their own visible slot.
            gameGoldSlot.gameObject.SetActive(false);
            speedLabel = BuildSpeedButton();
            AddIconButton(gameScreen, "Button Settings", settingsIcon, .044f, .941f, .21f, .989f, () => SetPaused(true));

            boardSlot = NewRect("Pixel art area", gameScreen);
            Place(boardSlot, .035f, CaveTop, .965f, .907f);
            var boardPanel = AddImageBox(boardSlot, "Pixel Art Board", 0f, 0f, 1f, 1f, FromHex("FFF7E7"));
            var frameShadow = boardPanel.gameObject.AddComponent<Shadow>();
            frameShadow.effectColor = new Color(.40f, .25f, .13f, .40f);
            frameShadow.effectDistance = new Vector2(0f, -BoardShadowDepth);
            AddImageBox(boardPanel, "Board surface", .031f, .031f, .969f, .969f, boardSurface);
            var pictureSlot = NewRect("Artwork bounds", boardPanel);
            Place(pictureSlot, .031f, .031f, .969f, .969f);
            var pictureFrame = NewRect("Artwork aspect", pictureSlot);
            boardFrame = pictureFrame.gameObject.AddComponent<AspectRatioFitter>();
            boardFrame.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            boardImage = new GameObject("Generated Pixel Art", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            boardImage.transform.SetParent(pictureFrame, false);
            boardImage.color = Color.white;
            boardImage.raycastTarget = false;
            boardGrid = NewRect("Board grid", boardImage.transform);
            var target = boardGrid.gameObject.AddComponent<Image>();
            target.color = Color.clear;
            var trigger = boardGrid.gameObject.AddComponent<EventTrigger>();
            var click = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
            click.callback.AddListener(data =>
            {
                var pointer = (PointerEventData)data;
                if (board == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    boardGrid, pointer.position, pointer.pressEventCamera, out var point)) return;
                var rect = boardGrid.rect;
                game.UseBoardBooster(Mathf.FloorToInt((point.x - rect.xMin) * board.Width / rect.width),
                    Mathf.FloorToInt((rect.yMax - point.y) * board.Height / rect.height));
            });
            trigger.triggers.Add(click);
            cookieMarkers = NewRect("Cookie counters", boardGrid);
            Stretch(cookieMarkers);
            keyMarkers = NewRect("Key markers", boardGrid);
            Stretch(keyMarkers);


            var queuePanel = NewRect("Queue", gameScreen);
            Place(queuePanel, .035f, QueueBottom, .965f, QueueBottom + QueueHeight);
            queueContainer = NewRect("Queue Columns", queuePanel);
            queueContainer.gameObject.AddComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.FitInParent;

            trayPanel = NewRect("Tray", gameScreen);
            Place(trayPanel, .035f, .336f, .965f, .421f);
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

            var boostArea = NewRect("Booster area", gameScreen);
            Place(boostArea, .035f, BoosterBottom, .965f, BoosterBottom + BoosterHeight);
            var boosts = NewRect("Booster row", boostArea);
            var boostFit = boosts.gameObject.AddComponent<AspectRatioFitter>();
            boostFit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            // Match the four queue columns above the boosters.
            boostFit.aspectRatio = 4 * QueueColumnPitch * QueueRowPitch * QueueHeight / BoosterHeight;
            AddBoosterButton(boosts, .01f, .24f, game.MoreSlot, "Slot", FlowGame.BoosterKind.Slot);
            AddBoosterButton(boosts, .26f, .49f, game.SweetPick, "Pick", FlowGame.BoosterKind.SweetPick);
            AddBoosterButton(boosts, .51f, .74f, game.StarBlaster, "Blaster", FlowGame.BoosterKind.Blaster);
            AddBoosterButton(boosts, .76f, .99f, game.UFO, "Ufo", FlowGame.BoosterKind.Ufo);


            slimeCave = AddImageBox(gameScreen, "Slime cave", .397f, .425f, .603f, CaveTop, FromHex("AA725B"));
            AddImageBox(slimeCave, "Cave stone", .035f, .13f, .965f, .98f, FromHex("DAA384"));
            AddImageBox(slimeCave, "Cave opening", .21f, .10f, .79f, .80f, FromHex("573132"));
            AddImageBox(slimeCave, "Cave floor", .17f, .03f, .83f, .16f, FromHex("BB8368"));

            if (game.TestMode)
                AddHomeControl(gameScreen, "Auto Win", null, "AUTO WIN", .685f, .429f, .961f, .469f, HomeTone.Orange, game.AutoWin);

            slimeLayer = NewRect("Slime animation layer", gameScreen);
            Stretch(slimeLayer);

            outcomeOverlay = NewRect("Level Outcome Overlay", gameScreen);
            Stretch(outcomeOverlay);
            var dim = AddImage(outcomeOverlay, "Dim", new Color(.16f, .09f, .17f, .66f), false);
            dim.raycastTarget = true;
            Stretch(dim.rectTransform);
            BuildVictory();
            winGoldSlot = PopupGoldSlot(outcomeOverlay, gameGoldSlot);
            outcomeOverlay.gameObject.SetActive(false);
            BuildRevive();

            pauseOverlay = NewRect("Pause Overlay", gameScreen);
            Stretch(pauseOverlay);
            var pauseDim = AddImage(pauseOverlay, "Modal Backdrop", new Color(.16f, .09f, .17f, .66f), false);
            Stretch(pauseDim.rectTransform);
            pauseDim.raycastTarget = true;
            var faces = Resources.Load<Texture2D>("Flow/PopupButtons");
            RectInt[] faceRects = {
                new RectInt(0,0,294,118), new RectInt(300,0,294,120)
            };
            for (int i = 0; i < faceRects.Length; i++)
            {
                var r = faceRects[i];
                popupArt[i] = Sprite.Create(faces, new Rect(r.x, faces.height-r.yMax, r.width, r.height),
                    new Vector2(.5f,.5f), 100f, 0, SpriteMeshType.FullRect);
            }
            var sheet = Resources.Load<Texture2D>("Flow/SettingsArt");
            Rect[] regions = { new Rect(620,458,133,136), new Rect(760,458,133,136), new Rect(900,458,133,136) };
            for (int i = 0; i < regions.Length; i++)
                settingsArt[i] = Sprite.Create(sheet, regions[i], new Vector2(.5f,.5f));
            var pausePanel = BuildSettings(pauseOverlay, true, () => SetPaused(false));
            RegisterPopup(pauseOverlay, pausePanel);
            BuildLeaveWarning();
            RectTransform clear = null;
            if (game.TestMode)
            {
                clear = AddFeaturePanel("Clear all data?", "gear", "Reset saved progress");
                AddHomeControl(picker, "Clear saved data", null, "Clear", .67f, .51f, .98f, .95f, HomeTone.Violet, () => OpenFeature(clear));
                AddFeatureText(clear, "Erase all player data and start over at Level 1? This cannot be undone.", .37f, .66f);
                AddButton(clear, "CANCEL", .10f, .10f, .48f, .27f, CloseFeatures);
                AddButton(clear, "CLEAR ALL", .52f, .10f, .90f, .27f, game.ClearSavedProgress, FromHex("FF8795"));
                openLevelPicker = BuildTestLevelPicker();
                AddTestSettingsButtons(pausePanel, clear);
            }
            BuildFeatureMenus(clear);
            var shopOverlay = NewRect("Heart shop overlay", contentArea);
            Stretch(shopOverlay);
            var backdrop = AddImage(shopOverlay, "Backdrop", new Color(.07f, .16f, .28f, .65f), false);
            Stretch(backdrop.rectTransform);
            backdrop.raycastTarget = true;
            var shopArea = NewRect("Heart shop area", shopOverlay);
            Place(shopArea, .10f, .15f, .90f, .88f);
            heartGoldSlot = PopupGoldSlot(shopOverlay);
            heartShop = RewardFrame(shopArea, "Heart shop", "Get Hearts");
            var heartArt = Resources.Load<Texture2D>("Flow/HeartShop");
            FramePart(heartShop, heartArt, new Rect(144, 140, 194, 98), 492, 644, 149, 140);
            heartShopClose = AddFrameClose(heartShop, "Close heart shop");
            heartSummary = AddText(heartShop, "Heart status", "", 29, FontStyle.Bold, FromHex("693411"), TextAnchor.MiddleCenter);
            Place(heartSummary.rectTransform, .05f, .50f, .95f, .635f);
            heartSummary.resizeTextForBestFit = true;
            heartSummary.resizeTextMaxSize = 29;
            Button ShopButton(string name, float bottom, bool ad)
            {
                var face = AddHomeSurface(heartShop, name, .19f, bottom, .81f, bottom + .14f, HomeTone.Lime);
                var button = AddPressButton(face.GetComponent<Image>(), () => ClaimHeart(ad));
                var icon = AddIcon(face, ad ? "play" : "coin", ad ? .09f : .23f, .25f, ad ? .25f : .42f, .84f);
                if (ad) icon.color = FromHex("336900");
                var label = AddText(face, ad ? "Ad" : "Price", ad ? "Watch Ad" : FlowGame.HeartPrice.ToString(),
                    34, FontStyle.Bold, FromHex("336900"), TextAnchor.MiddleCenter);
                Place(label.rectTransform, ad ? .25f : .42f, .15f, ad ? .94f : .8f, .93f);
                label.resizeTextForBestFit = true;
                label.resizeTextMaxSize = 34;
                return button;
            }
            buyHeart = ShopButton("Buy one heart", .343f, false);
            watchHeartAd = ShopButton("Ad for one heart", .18f, true);
            heartFeedback = AddText(heartShop, "Shop feedback", "", 21, FontStyle.Bold, FromHex("693411"), TextAnchor.MiddleCenter);
            Place(heartFeedback.rectTransform, .08f, .08f, .92f, .17f);
            heartFeedback.resizeTextForBestFit = true;
            heartFeedback.resizeTextMaxSize = 21;
            featurePanels.Add(shopOverlay);
            shopOverlay.gameObject.SetActive(false);
            BuildSpeedMenu();
            BuildBoosterShop();
            SetPaused(false);
            RefreshViewport();
            EnsureTraySlots();
        }

        private readonly List<(FlowGame.BoosterKind Kind, Text Count, RectTransform Tile, Image Plus, Sprite Icon, Image Art, RectTransform Locked)> boosterStates = new();

        private Image BoosterArt(Transform parent, string path, float x, float y, float right, float top)
        {
            if (!featureIcons.TryGetValue(path, out var sprite))
            {
                sprite = LoadFlowSprite(path);
                featureIcons.Add(path, sprite);
            }
            var image = AddImage(parent, path, Color.white, false);
            image.sprite = sprite;
            image.preserveAspect = true;
            Place(image.rectTransform, x, y, right, top);
            return image;
        }

        private void AddBoosterButton(Transform parent, float left, float right,
            Action action, string symbol, FlowGame.BoosterKind kind)
        {
            var tile = AddSquareTile(parent, FlowGame.BoosterName(kind), left, .05f, right, .99f);
            var hit = tile.GetComponent<Image>();
            hit.color = Color.clear;
            hit.raycastTarget = true;

            // BoosterLayout uses a 200-unit hit area, 184-unit frame and 160-unit icon.
            var face = BoosterArt(tile, "Boosters/Frame", .04f, .04f, .96f, .96f);
            var icon = BoosterArt(tile, kind==FlowGame.BoosterKind.Blaster?"Events/CannonGun":"BattlePass/" + symbol, .10f, .16f, .90f, .96f);
            var button = tile.gameObject.AddComponent<FlowPressButton>();
            button.Timing = FlowPressButton.TapTiming.Gameplay;
            button.targetGraphic = face;
            button.onClick.AddListener(() =>
            {
                if (TutorialOpen && !TryTutorialBooster(kind)) return;
                game.Audio.Play(FlowAudio.Cue.Tap);
                action();
            });

            var countBadge = BoosterArt(tile, "Boosters/Count", .632f, .025f, 1.012f, .425f);
            var plus = BoosterArt(tile, "Boosters/Plus", .632f, .025f, 1.012f, .425f);
            var count = AddBoosterLabel(countBadge.rectTransform, "", FromHex("532906"), .16f, .22f, .84f, .87f);
            var locked = NewRect("Locked booster", tile);
            Stretch(locked);
            BoosterArt(locked, "BattlePass/Lock", .29f, .34f, .71f, .82f);
            var tag = AddImageBox(locked, "Unlock level", .10f, .045f, .90f, .355f, FromHex("71402B"));
            AddBoosterLabel(tag, "Lv. " + FlowGame.BoosterLevel(kind), Color.white, .03f, .02f, .97f, .98f);
            boosterStates.Add((kind, count, tile, plus, icon.sprite, icon, locked));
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
            RefreshFocus();
            foreach (var badge in boosterStates)
            {
                badge.Tile.localScale = Vector3.one * (game.Targeting == badge.Kind ? 1.13f : 1f);
                int uses = game.BoosterUses(badge.Kind);
                bool used = badge.Kind == FlowGame.BoosterKind.Slot && game.SlimeSlotUsed;
                bool unlocked = game.BoosterUnlocked(badge.Kind);
                badge.Tile.GetComponent<FlowPressButton>().interactable = (unlocked || badge.Kind==FlowGame.BoosterKind.Blaster) && !used;
                badge.Locked.gameObject.SetActive(!unlocked);
                badge.Art.gameObject.SetActive(unlocked);
                badge.Count.transform.parent.gameObject.SetActive(unlocked && (used || uses > 0));
                badge.Plus.gameObject.SetActive(unlocked && !used && uses == 0);
                badge.Count.text = used ? "–" : uses.ToString();
            }
        }


        internal FlowGame.BoosterKind? ShopBooster { get; private set; }
        private Text shopHearts, shopRefill;
        private Action<FlowGame.BoosterKind> showBoosterOffer;
        internal void OpenBoosterShop(FlowGame.BoosterKind kind)
        {
            if (game.BoosterUnlocked(kind)) showBoosterOffer(kind);
        }

        private void BuildBoosterShop()
        {
            var overlay = NewRect("Booster shop",contentArea);
            Stretch(overlay);
            var dim = AddImage(overlay,"Dim",new Color(.14f,.07f,.1f,.7f),false);
            Stretch(dim.rectTransform);
            dim.raycastTarget = true;
            var slot = PopupGoldSlot(overlay,gameGoldSlot);
            AddHeartCounter(overlay, "Shop hearts", out shopHearts, out shopRefill);
            var area = NewRect("Booster area",overlay);
            Place(area,.098f,.13f,.902f,.89f);
            var panel = RewardFrame(area,"Booster panel","Booster");
            panel.GetComponent<AspectRatioFitter>().aspectRatio = 322f/454f;
            AddFrameClose(panel,"Close booster shop");
            Text Label(string name, int size,float bottom,float top)
            {
                var text = AddText(panel,name,"",size,FontStyle.Bold,FromHex("163857"),TextAnchor.MiddleCenter);
                Place(text.rectTransform,.07f,bottom,.93f,top);
                text.resizeTextForBestFit = true;
                text.resizeTextMaxSize = size;
                return text;
            }
            var title = Label("Booster name",39,.70f,.79f);
            var art = AddImage(panel,"Booster icon",Color.white,false);
            art.preserveAspect = true;
            Place(art.rectTransform,.31f,.404f,.69f,.675f);
            var description = Label("Booster description",25,.286f,.395f);
            var status = Label("Booster feedback",21,.067f,.122f);
            var buy = AddHomeControl(panel,"Buy booster",null,"Get x3",.295f,.129f,.705f,.267f,HomeTone.Lime,Purchase);
            Place(buy.GetComponentInChildren<Text>().rectTransform,.06f,.48f,.94f,.95f);
            AddIcon(buy.transform,"coin",.24f,.147f,.413f,.49f);
            var price = AddBoosterLabel(buy.transform,"",FromHex("55320F"),.41f,.15f,.77f,.495f);
            void Purchase()
            {
                if (!ShopBooster.HasValue || game.IsSpeedAdPending) return;
                game.PurchaseBooster(ShopBooster.Value,error =>
                {
                    if (error != null) { status.text = error; return; }
                    RefreshBoosterStates();
                    RefreshGold();
                    CloseFeatures();
                });
            }
            showBoosterOffer = kind =>
            {
                var badge = boosterStates.Find(item => item.Kind == kind);
                title.text = badge.Tile.name;
                art.sprite = badge.Icon;
                description.text = kind switch
                {
                    FlowGame.BoosterKind.Slot => "Add one tray slot. Once per level.",
                    FlowGame.BoosterKind.SweetPick => "Pick a block from any visible row.",
                    FlowGame.BoosterKind.Blaster => "Blast a portion of the pixels",
                    _ => "Suck up all pixels of one color."
                };
                price.text = FlowGame.BoosterPrice(kind).ToString();
                status.text = "";
                UpdateAll();
                OpenFeature(area,slot);
                ShopBooster = kind;
                levelText.enabled = false;
                game.RefreshHeartDisplay(true);
            };
            featurePanels.Add(overlay);
            overlay.gameObject.SetActive(false);
        }

        private Text SpeedCaption(Transform parent, string value, int size, float x, float y, float right, float top)
        {
            var text = AddText(parent, "Speed caption", value, size, FontStyle.Bold, FromHex("643319"), TextAnchor.MiddleCenter);
            Place(text.rectTransform, x, y, right, top);
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 9;
            text.resizeTextMaxSize = size;
            return text;
        }

        private Text BuildSpeedButton()
        {
            var hit = AddImage(gameScreen, "Speed", Color.clear, false);
            speedButton = hit.gameObject;
            Place(hit.rectTransform, SpeedLeft, HeaderCenter - .032f, SpeedRight, HeaderCenter + .032f);
            var visual = NewRect("Speed press", hit.transform);
            Stretch(visual);
            var button = AddPressButton(hit, OpenSpeedMenu);
            button.Visual = visual;
            button.Timing = FlowPressButton.TapTiming.Gameplay;
            var face = AddHomeSurface(visual, "Fast forward", 0, 0, 1, 1, HomeTone.Lime);
            speedButtonFace = face.GetComponent<Image>();
            if (Resources.Load<TextAsset>("Flow/Events/FxSpeedUpidle_top") != null)
            {
                var fx = NewRect("SpeedUpUnlimitedFx", face);
                Place(fx, -.18f, -.32f, 1.18f, 1.32f);
                fx.gameObject.AddComponent<FlowSpinMesh>().Clip("Flow/Events/FxSpeedUp", "idle_top", 260f);
                speedUnlimitedFx = fx.gameObject;
                speedUnlimitedFx.SetActive(false);
            }
            var fit = face.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = 84f / 36f;
            for (int i = 0; i < 2; i++)
            {
                float x = .065f + .13f * i;
                var arrow = AddIcon(face, "play", x, .27f, x+.17f, .83f);
                arrow.color = Color.white;
                var edge = arrow.gameObject.AddComponent<Outline>();
                edge.effectColor = FromHex("20420C");
                edge.effectDistance = new Vector2(1,-1);
            }
            var label = SpeedCaption(face, SpeedText(1), 29, .37f,.13f,.93f,.96f);
            label.color = Color.white;
            var outline = label.gameObject.AddComponent<Outline>();
            outline.effectColor = FromHex("20420C");
            outline.effectDistance = new Vector2(1.5f,-1.5f);
            speedTimer = SpeedCaption(face,"",21,0,-.46f,1,.03f);
            speedTimer.color = Color.white;
            speedTimer.gameObject.AddComponent<Outline>().effectColor = FromHex("54270A");
            return label;
        }

        private void BuildSpeedMenu()
        {
            var overlay = NewRect("Speed overlay", contentArea);
            Stretch(overlay);
            var dim = AddImage(overlay,"Dim",new Color(.14f,.07f,.1f,.7f),false);
            // The panel stays in the safe area. Cover the reserved banner and side margins too.
            Place(dim.rectTransform,-1,-1,2,2);
            dim.raycastTarget = true;
            speedGoldSlot = PopupGoldSlot(overlay,gameGoldSlot);
            speedMenu = NewRect("Speed area",overlay);
            Place(speedMenu,.098f,.11f,.902f,.89f);
            var panel = RewardFrame(speedMenu,"Speed panel","Speed Up");
            AddFrameClose(panel,"Button Close Game speed");
            speedFeedback = SpeedCaption(panel,"",28,.09f,.718f,.91f,.8f);
            for (int i = 0; i < 3; i++)
            {
                int speed = i+1;
                float y = .517f - .20f*i;
                var row = AddImageBox(panel,"Speed "+speed,.079f,y,.921f,y+.177f,FromHex("FFF9E8"));
                SpeedCaption(row,SpeedText(speed),43,.015f,.41f,.355f,.94f);
                speedOptions[i] = SpeedCaption(row,"",22,.008f,.095f,.362f,.445f);
                speedActions[i] = AddHomeControl(row,"Use speed "+speed,null,"Use",.41f,.16f,.96f,.84f,
                    HomeTone.Lime,()=>ChooseSpeed(speed));
                speedSelected[i] = SpeedCaption(row,"Active",29,.41f,.16f,.96f,.84f);
                speedSelected[i].color = FromHex("407908");
                if (i == 0) continue;
                bool dualOffer = i == 1;
                var ad = AddHomeControl(row,"Watch speed "+speed,null,dualOffer ? "Ad" : "Watch Ad",
                    dualOffer ? .697f : .41f,.16f,.96f,.84f,
                    HomeTone.Orange,()=>ChooseSpeed(speed));
                speedAds[i] = ad;
                var caption = ad.GetComponentInChildren<Text>();
                Place(caption.rectTransform,dualOffer ? .38f : .23f,.14f,.91f,.94f);
                AddIcon(ad.transform,"play",dualOffer ? .065f : .09f,.27f,dualOffer ? .40f : .26f,.8f).color = Color.white;
                if (!dualOffer) continue;
                buySpeed2 = AddHomeControl(row,"Buy speed",null,FlowGame.Speed2Price.ToString(),
                    .37f,.16f,.677f,.84f,HomeTone.Lime,() =>
                    {
                        if (game.IsSpeedAdPending) return;
                        string error = game.BuySpeed2();
                        if (error == null) CloseFeatures();
                        else SetSpeedFeedback(error, true);
                    });
                Place(buySpeed2.GetComponentInChildren<Text>().rectTransform,.41f,.14f,.92f,.94f);
                AddIcon(buySpeed2.transform,"coin",.075f,.24f,.415f,.84f);
            }
            featurePanels.Add(overlay);
            overlay.gameObject.SetActive(false);
        }

        private void SetSpeedFeedback(string message, bool error = false)
        {
            speedFeedback.resizeTextMaxSize = error ? 23 : 28;
            speedFeedback.text = message;
            speedFeedback.color = FromHex(error ? "992D10" : "643319");
        }

        private static string SpeedText(int tier) =>
            FlowGame.SpeedMultiplier(tier).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "\u00D7";

        private void OpenSpeedMenu()
        {
            if (!game.SpeedUnlocked) return;
            if (game.CannonBusy || game.Targeting.HasValue || game.IsSpeedAdPending || game.IsCompleted || (IsPaused && !TeachingSpeed)) return;
            SetSpeedFeedback("Choose your game speed");
            OpenFeature(speedMenu, speedGoldSlot);
            if (TeachingSpeed) GuideSpeedChoice();
            speedMenu.GetComponent<CanvasGroup>().interactable = true;
            lastPaidSeconds = -1;
            RefreshSpeedPurchase();
        }

        private static string SpeedTime(int seconds)
        {
            if (seconds <= 0) return "";
            if (seconds >= 86400) return $"{seconds / 86400}d {(seconds % 86400) / 3600:00}h";
            return $"{seconds / 60:00}:{seconds % 60:00}";
        }

        public void RefreshSpeedPurchase()
        {
            int paidSeconds = Mathf.CeilToInt((float)game.PaidSpeed2Remaining.TotalSeconds);
            int doubleSeconds = Mathf.CeilToInt((float)game.EffectiveDoubleSpeedRemaining.TotalSeconds);
            if (paidSeconds == lastPaidSeconds && doubleSeconds == lastDoubleSeconds && lastSpeedTier == game.GameplaySpeed) return;
            lastPaidSeconds = paidSeconds;
            lastDoubleSeconds = doubleSeconds;
            lastSpeedTier = game.GameplaySpeed;
            speedLabel.text = SpeedText(lastSpeedTier);
            speedTimer.text = SpeedTime(lastSpeedTier == 3 ? doubleSeconds : lastSpeedTier == 2 ? paidSeconds : 0);
            if (speedButtonFace != null)
            {
                bool unlimited = game.HasUnlimitedSpeedUp;
                if (speedUnlimitedFx != null) speedUnlimitedFx.SetActive(unlimited);
                var sp = unlimited ? EventSprite(lastSpeedTier == 3 ? "SpeedUpBtnOn" : "SpeedUpBtnOff") : null;
                speedButtonFace.sprite = sp ?? homeSkins[(int)HomeTone.Lime];
            }
            if (!speedMenu.parent.gameObject.activeSelf) return;
            for (int i = 0; i < 3; i++)
            {
                bool unlocked = game.IsSpeedUnlocked(i+1);
                bool selected = unlocked && lastSpeedTier == i+1;
                speedSelected[i].gameObject.SetActive(selected);
                speedActions[i].gameObject.SetActive(unlocked && !selected);
                if (i > 0) speedAds[i].gameObject.SetActive(!unlocked);
                int seconds = i == 2 ? doubleSeconds : paidSeconds;
                speedOptions[i].text = i == 0 ? "Always free" : seconds > 0 ? SpeedTime(seconds) :
                    i == 1 && !unlocked ? "15 min (gold)" : "This level";
            }
            buySpeed2.gameObject.SetActive(!game.IsSpeedUnlocked(2));
        }

        private void ChooseSpeed(int speed)
        {
            if (game.IsSpeedAdPending || (TeachingSpeed && speed != 2)) return;
            var group = speedMenu.GetComponent<CanvasGroup>();
            if (!game.IsSpeedUnlocked(speed))
            {
                SetSpeedFeedback("Opening rewarded ad...");
                group.interactable = false;
            }
            game.SelectGameplaySpeed(speed, error =>
            {
                group.interactable = true;
                if (error != null)
                {
                    SetSpeedFeedback(error, true);
                    return;
                }
                if (TeachingSpeed) FinishSpeedLesson();
                CloseFeatures();
                RefreshSpeedPurchase();
            });
        }

        private Action<float> tickDaily;

        // The four gifts share the same silhouette on 200 x 200 cards.
        // Trace the ribbon and lid seam in vertical strips, leaving the card behind.
        private static Sprite GiftPart(Sprite card, bool lid)
        {
            var part = Sprite.Create(card.texture, card.rect, Vector2.one * .5f, 100f, 0, SpriteMeshType.FullRect);
            Vector3[] strips = lid ? new Vector3[]
            {
                new(38,55,74), new(41,52,83), new(51,48,89), new(53,39,89),
                new(58,32,93), new(70,32,98), new(90,41,108), new(101,39,108),
                new(119,24,103), new(140,25,94), new(146,31,90), new(147,49,90),
                new(159,54,82), new(161,56,74)
            } : new Vector3[]
            {
                new(44,84,86), new(50,88,124), new(61,93,134), new(90,105,150),
                new(101,106,150), new(132,94,140), new(147,88,130), new(155,83,85)
            };
            var vertices = new Vector2[strips.Length * 2];
            var indices = new ushort[(strips.Length - 1) * 6];
            for (int i = 0; i < strips.Length; i++)
            {
                Vector3 p = strips[i];
                vertices[2*i] = new Vector2(p.x, 200f - p.y) * (card.rect.width / 200f);
                vertices[2*i+1] = new Vector2(p.x, 200f - p.z) * (card.rect.width / 200f);
                if (i == 0) continue;
                int offset = (i - 1) * 6;
                ushort v = (ushort)(2*i);
                indices[offset] = (ushort)(v-2);
                indices[offset+1] = v;
                indices[offset+2] = (ushort)(v-1);
                indices[offset+3] = (ushort)(v-1);
                indices[offset+4] = v;
                indices[offset+5] = (ushort)(v+1);
            }
            part.OverrideGeometry(vertices, indices);
            return part;
        }

        private void BuildFeatureMenus(RectTransform clearDataPanel)
        {
            var overlay = NewRect("Home settings overlay", contentArea);
            Stretch(overlay);
            var dim = AddImage(overlay, "Backdrop", new Color(.12f,.08f,.06f,.62f), false);
            Stretch(dim.rectTransform);
            dim.raycastTarget = true;
            var settings = BuildSettings(overlay, false, CloseFeatures);
            var privacyButton = AddSettingsRow(settings, "Ad privacy", clearDataPanel != null ? 2 : 1, () => game.videoAds.Privacy());
            refreshPrivacy = () => privacyButton.gameObject.SetActive(game.videoAds != null && game.videoAds.NeedsPrivacy);
            if (clearDataPanel != null) AddTestSettingsButtons(settings, clearDataPanel);
#if UNITY_ANDROID && !UNITY_EDITOR
            Text alertLabel=null;
            string AlertText()=>FlowGame.RushAlertsEnabled?"Rush alerts: ON":"Rush alerts: OFF";
            var alerts=AddSettingsRow(settings,AlertText(),clearDataPanel!=null?3:0,()=>{
                game.ToggleRushAlerts();
                alertLabel.text=AlertText();
            });
            alertLabel=alerts.GetComponentInChildren<Text>(true);
#endif
            featurePanels.Add(overlay);
            overlay.gameObject.SetActive(false);

            var dailyOverlay = NewRect("Daily reward overlay", contentArea);
            Stretch(dailyOverlay);
            var curtain = AddImage(dailyOverlay,"Backdrop",new Color(.15f,.09f,.08f,.62f),false);
            Stretch(curtain.rectTransform);
            curtain.raycastTarget = true;
            var daily = NewRect("Daily reward area",dailyOverlay);
            Place(daily,.045f,.045f,.955f,.90f);
            var dailyGoldSlot = PopupGoldSlot(dailyOverlay);
            var panelRect = RewardFrame(daily, "Daily reward panel", "Daily Reward", footer: true);
            var dailyClose = AddFrameClose(panelRect, "Close daily");
            var status = AddText(panelRect,"Daily status","",26,FontStyle.Bold,FromHex("743917"),TextAnchor.MiddleCenter);
            Place(status.rectTransform,.10f,.095f,.90f,.18f);
            status.resizeTextForBestFit = true;
            status.resizeTextMaxSize = 26;
            Button reclaim = null;
            Button[] baskets = null;
            var basketMeshes = new FlowSpinMesh[9];
            var basketLabels = new Text[9];
            RectTransform reveal = null;
            reclaim = AddHomeControl(panelRect,"Reclaim daily reward",null,"Reclaim Ad",.32f,.02f,.68f,.095f,
                HomeTone.Lime,() =>
                {
                    if (!game.DailyReclaimAvailable || game.IsSpeedAdPending) return;
                    status.text = "Watching ad...";
                    var before = game.Gold;
                    game.RequestDailyReclaim(error =>
                    {
                        if (error != null) { status.text = error; return; }
                        if (game.TryReclaimDailyReward())
                        {
                            RefreshBoosterStates();
                            status.text = "Reward reclaimed!";
                            FlyGold(dailyGoldSlot, game.Gold - before, delay: .05f);
                            RefreshDailyReward();
                        }
                    });
                });
            var reclaimCaption = reclaim.GetComponentInChildren<Text>();
            Place(reclaimCaption.rectTransform,.24f,.06f,.98f,.96f);
            reclaimCaption.resizeTextForBestFit = true;
            reclaimCaption.resizeTextMaxSize = 29;
            var reclaimAdIcon = AddImage(reclaim.transform,"Ad icon",Color.white,false);
            reclaimAdIcon.sprite = LoadFlowSprite("VideoReward");
            reclaimAdIcon.preserveAspect = true;
            Place(reclaimAdIcon.rectTransform,.045f,.04f,.245f,.97f);
            baskets = new Button[9];
            var sheet = Resources.Load<Texture2D>("Flow/DailyBoxes");
            var gifts = new Sprite[4];
            var lids = new Sprite[4];
            var bases = new Sprite[4];
            int width = sheet.width / gifts.Length;
            for (int i=0;i<gifts.Length;i++)
            {
                gifts[i]=Sprite.Create(sheet,new Rect(i*width,0,width,sheet.height),new Vector2(.5f,.5f));
                lids[i] = GiftPart(gifts[i], true);
                bases[i] = GiftPart(gifts[i], false);
            }
            BuildDailyUnlock(gifts[0]);
            reveal = NewRect("Daily reward reveal", dailyOverlay);
            Stretch(reveal);
            dailyGoldSlot.SetAsLastSibling();
            var shade = AddImage(reveal,"Reward backdrop",new Color(.19f,.10f,.12f,.84f),false);
            Stretch(shade.rectTransform);
            shade.raycastTarget = true;
            var box = NewRect("Opening gift", reveal);
            box.sizeDelta = Vector2.one * 340f;
            var bottom = AddImage(box, "Box base", Color.white, false);
            var lid = AddImage(box, "Box lid", Color.white, false);
            bottom.useSpriteMesh = lid.useSpriteMesh = true;
            // uGUI normalizes each mesh to its own bounds. Keep both at the same pixel scale.
            bottom.rectTransform.sizeDelta = (Vector2)bases[0].bounds.size * (340f * bases[0].pixelsPerUnit / width);
            lid.rectTransform.sizeDelta = (Vector2)lids[0].bounds.size * (340f * lids[0].pixelsPerUnit / width);
            var prizeLabel = AddText(reveal,"Reward amount","",36,FontStyle.Bold,Color.white,TextAnchor.MiddleCenter);
            Place(prizeLabel.rectTransform,.06f,.35f,.94f,.46f);
            var icons = new[]
            {
                AddIcon(reveal, "coin", .34f, .48f, .66f, .65f),
                BoosterArt(reveal, "BattlePass/Infinite", .34f, .48f, .66f, .65f),
                BoosterArt(reveal, "BattlePass/Speed", .34f, .48f, .66f, .65f)
            };
            var next = AddText(reveal,"Continue","Tap to continue",22,FontStyle.Bold,Color.white,TextAnchor.MiddleCenter);
            Place(next.rectTransform,.08f,.20f,.92f,.31f);
            var dismiss = shade.gameObject.AddComponent<Button>();
            dismiss.transition = Selectable.Transition.None;
            dismiss.targetGraphic = shade;
            dismiss.onClick.AddListener(CloseFeatures);
            var revealClose = AddIconButton(reveal, "Close daily reward", closeIcon,
                .82f, .78f, .95f, .89f, CloseFeatures);
            bool hasSpineBasket = Resources.Load<TextAsset>("Flow/Events/DailyBasketidle_close") != null;
            void RefreshDailyReward()
            {
                reveal.gameObject.SetActive(false);
                panelRect.gameObject.SetActive(true);
                dailyClose.gameObject.SetActive(!game.FirstDailyClaim);
                bool available = game.DailyRewardAvailable;
                dailyDot.SetActive(available);
                reclaim.gameObject.SetActive(game.DailyReclaimAvailable);
                reclaim.interactable = game.DailyReclaimAvailable && !game.IsSpeedAdPending;
                if (available) game.GetDailyBasketOrder();
                for (int i = 0; i < baskets.Length; i++)
                {
                    baskets[i].interactable = available;
                    if (basketLabels[i] != null) basketLabels[i].text = "";
                    if (basketMeshes[i] != null)
                    {
                        basketMeshes[i].color = available ? Color.white : new Color(.65f, .65f, .65f, 1f);
                        basketMeshes[i].Clip("Flow/Events/DailyBasket", available ? "idle_close" : "idle_open", 270f, false);
                    }
                }
                status.text = available ? "Pick a gift basket" : "Next gift tomorrow";
            }
            void SelectBasket(int basketIndex, RectTransform selected)
            {
                if (reveal.gameObject.activeSelf) return;
                int before = game.Gold;
                if (!game.TryClaimDailyBasket(basketIndex, out var chosen, out var order)) { RefreshDailyReward(); return; }
                game.Audio.EventSound("ui_ShowReward");
                RefreshBoosterStates();
                RefreshGold();
                dailyDot.SetActive(false);
                reclaim.gameObject.SetActive(game.DailyReclaimAvailable);
                reclaim.interactable = game.DailyReclaimAvailable && !game.IsSpeedAdPending;
                // Exact 0.68 DailyLoginPopup two-stage reveal (RID 12784 RevealSelectedBasket -> RID 12785 RevealOtherBaskets):
                // 0.28s selected basket reveal with 1.08x pop scale, then open the remaining 8 dimmed baskets.
                for (int i = 0; i < baskets.Length; i++) baskets[i].interactable = false;
                void RevealBasketAt(int idx, bool picked)
                {
                    var p = FlowGame.DailyLoginRewards[order[idx]];
                    if (basketMeshes[idx] != null)
                    {
                        basketMeshes[idx].color = picked ? Color.white : new Color(.62f, .62f, .68f, 1f);
                        basketMeshes[idx].Clip("Flow/Events/DailyBasket", picked ? "open_choosen" : "open_other", 270f, false, "idle_open");
                        if (picked) basketMeshes[idx].transform.localScale = Vector3.one * 1.08f;
                    }
                    if (basketLabels[idx] != null)
                    {
                        basketLabels[idx].color = picked ? FromHex("FFF3A1") : new Color(1, 1, 1, .82f);
                        basketLabels[idx].text = p.Type == 1 ? "+" + p.Amount : p.Type == 3 ? p.Amount + "m ♥" : p.Amount + "m 2×";
                    }
                }
                RevealBasketAt(basketIndex, true);
                bool othersRevealed = false;
                string reward = game.DailyPrize;
                int icon = chosen.Type == 3 ? 1 : chosen.Type == 17 ? 2 : 0;
                for (int i=0;i<icons.Length;i++) icons[i].gameObject.SetActive(i==icon);
                prizeLabel.text = reward;
                dailyClose.gameObject.SetActive(false);
                reveal.gameObject.SetActive(false);
                bottom.sprite = bases[basketIndex % gifts.Length];
                lid.sprite = lids[basketIndex % gifts.Length];
                var prize = icons[icon].rectTransform;
                var start = (Vector2)reveal.InverseTransformPoint(selected.position);
                float elapsed = 0f;
                const float othersDelay = .28f; // DailyLoginConfig trailing float[0] = 0.28s
                const float revealDelay = .85f;
                void Animate(float dt)
                {
                    elapsed += dt;
                    if (!othersRevealed && elapsed >= othersDelay)
                    {
                        othersRevealed = true;
                        if (basketMeshes[basketIndex] != null) basketMeshes[basketIndex].transform.localScale = Vector3.one;
                        for (int i = 0; i < baskets.Length; i++)
                            if (i != basketIndex) RevealBasketAt(i, false);
                    }
                    if (elapsed < revealDelay) return;
                    if (!reveal.gameObject.activeSelf)
                    {
                        reveal.gameObject.SetActive(true);
                        if (game.Gold > before) FlyGold(icons[0].rectTransform, game.Gold - before, delay: .55f);
                    }
                    float t = elapsed - revealDelay;
                    float lift = Mathf.SmoothStep(0, 1, t / .24f);
                    float open = Mathf.SmoothStep(0, 1, (t - .30f) / .28f);
                    float pop = Mathf.SmoothStep(0, 1, (t - .40f) / .24f);
                    if (lift >= 1f && panelRect.gameObject.activeSelf) panelRect.gameObject.SetActive(false);
                    box.anchoredPosition = Vector2.Lerp(start, Vector2.zero, lift);
                    box.localScale = Vector3.one * Mathf.Lerp(.48f, 1f, lift);
                    box.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 45f) * 7f * lift * (1f - open));
                    lid.rectTransform.anchoredPosition = new Vector2(94f, 210f) * open;
                    lid.rectTransform.localRotation = Quaternion.Euler(0, 0, -38f * open);
                    bottom.rectTransform.anchoredPosition = Vector2.down * (110f * open);
                    bottom.color = lid.color = new Color(1, 1, 1, 1f - open);
                    prize.localScale = Vector3.one * (pop + .18f * Mathf.Sin(pop * Mathf.PI));
                    prizeLabel.gameObject.SetActive(pop > .4f);
                    next.gameObject.SetActive(pop >= 1f);
                    revealClose.gameObject.SetActive(pop >= 1f);
                    dismiss.interactable = pop >= 1f;
                    if (pop >= 1f) tickDaily = null;
                }
                tickDaily = Animate;
                Animate(0);
            }
            for (int i=0;i<baskets.Length;i++)
            {
                float x=.082f+i%3*.288f, y=.596f-i/3*.198f;
                var cell=NewRect("Gift basket " + (i+1), panelRect);
                Place(cell,x,y,x+.26f,y+.19f);
                var hit=cell.gameObject.AddComponent<Image>();
                hit.color=Color.clear;
                hit.raycastTarget=true;
                if (hasSpineBasket)
                {
                    var meshRect=NewRect("Basket Spine", cell);
                    Stretch(meshRect);
                    var sm=meshRect.gameObject.AddComponent<FlowSpinMesh>();
                    sm.Clip("Flow/Events/DailyBasket","idle_close",270f,false);
                    basketMeshes[i]=sm;
                }
                else
                {
                    var image=AddImage(cell,"Fallback box",Color.white,false);
                    Stretch(image.rectTransform);
                    image.sprite=gifts[i % gifts.Length];
                    image.preserveAspect=true;
                }
                var lbl=AddText(cell,"Basket prize","",21,FontStyle.Bold,Color.white,TextAnchor.LowerCenter);
                Place(lbl.rectTransform,0,.02f,1,.42f);
                lbl.gameObject.AddComponent<Outline>().effectColor=FromHex("421E0A");
                basketLabels[i]=lbl;
                var button=cell.gameObject.AddComponent<FlowPressButton>();
                button.targetGraphic=hit;
                int index = i;
                button.onClick.AddListener(() => SelectBasket(index, cell));
                baskets[i]=button;
            }
            tickGifts = time =>
            {
                if (!panelRect.gameObject.activeInHierarchy || !baskets[0].interactable) return;
                for (int i = 0; i < baskets.Length; i++)
                {
                    float phase = time / (3.8f + i * .24f) + i * .381966f;
                    float wave = Mathf.Sin(phase * Mathf.PI * 2f);
                    baskets[i].transform.localRotation = Quaternion.Euler(0, 0, 1.5f * wave);
                }
            };
            featurePanels.Add(dailyOverlay);
            dailyOverlay.gameObject.SetActive(false);

            BuildProfile();
            BuildRank();

            BuildPass();

            BuildSlimeCollection();
            BuildVideoRewards();
            BuildFoodStreak();
            BuildLiveEvents();
            // Both buttons use the fitted size of Settings, including on a wide Home canvas.
            var headerSlot = NewRect("Home shortcuts", home);
            Place(headerSlot, .044f, HomeHeaderBottom, .21f, HomeHeaderTop);
            var iconSize = NewRect("Settings bounds", headerSlot);
            var fit = iconSize.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = settingsIcon.rect.width / settingsIcon.rect.height;
            AddIconButton(iconSize, "Settings", settingsIcon, 0, 0, 1, 1,
                () => { refreshPrivacy(); OpenFeature((RectTransform)settings.parent); });
            // The wood rim occupies 252 of 268 pixels. Leave 2/3 of one rim between buttons.
            const float rankOffset = (1f + 2f / 3f) * (252f / 268f);
            rankButton = AddIconButton(iconSize, "Rank", LoadFlowSprite("RankButton"),
                rankOffset, 0, rankOffset + 1, 1, OpenRank);
            openDaily = () =>
            {
                if (!game.DailyUnlocked) return;
                RefreshDailyReward();
                OpenFeature(daily, dailyGoldSlot);
                game.MarkDailyShown();
            };
            dailyButton = AddHomeControl(home, "Daily Reward", "gift", "Daily", .04f, .825f, .22f, .915f, HomeTone.Blue, openDaily);
            dailyDot = RewardDot(dailyButton,"Daily red dot");
            bool hasPassSpine = Resources.Load<TextAsset>("Flow/Events/PassIconidle") != null;
            passButton = AddHomeControl(home, "Battle Pass", hasPassSpine ? null : "home-ticket", hasPassSpine ? "" : "Pass", .04f, .615f, .22f, .705f, HomeTone.Violet, openPass);
            if (hasPassSpine)
            {
                var passSpineRect = NewRect("BattlePass Spine", passButton.transform);
                Place(passSpineRect, .18f, .40f, .82f, .99f);
                passSpineRect.gameObject.AddComponent<FlowSpinMesh>().Clip("Flow/Events/PassIcon", "idle", 160f);
                ProfileText(passButton.transform, "Pass caption", "Pass", .03f, .04f, .97f, .36f, 20);
            }
            passDot = RewardDot(passButton,"Pass red dot");
        }

        private Button dailyButton, rankButton, passButton, heartShopClose;
        private RectTransform dailyUnlockArea;

        private void BuildDailyUnlock(Sprite gift)
        {
            var overlay = NewRect("Daily unlock", contentArea);
            Stretch(overlay);
            var dim = AddImage(overlay, "Backdrop", new Color(.15f,.09f,.08f,.68f), false);
            Place(dim.rectTransform,-1,-1,2,2);
            dim.raycastTarget = true;
            dailyUnlockArea = NewRect("Daily unlock area", overlay);
            Place(dailyUnlockArea,.11f,.17f,.89f,.83f);
            var panel = RewardFrame(dailyUnlockArea, "Daily unlock panel", "Daily Reward");
            SpeedCaption(panel,"Unlocked!",42,.10f,.71f,.90f,.84f);
            var box = AddImage(panel, "Unlocked gift", Color.white, false);
            box.sprite = gift;
            box.preserveAspect = true;
            Place(box.rectTransform,.25f,.405f,.75f,.705f);
            SpeedCaption(panel,"Come back every day\nto collect a gift!",29,.08f,.24f,.92f,.4f);
            AddHomeControl(panel,"Go to Daily Reward",null,"Go To",.22f,.075f,.78f,.224f,
                HomeTone.Orange,game.ContinueToDaily);
            RegisterPopup(overlay,panel);
            featurePanels.Add(overlay);
            overlay.gameObject.SetActive(false);
        }
        private GameObject dailyDot, passDot;
        private Action openDaily;

        private GameObject RewardDot(Button button, string name)
        {
            var badge = NewRect("Badge bounds", button.transform);
            var fit = badge.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            var sprite = button.GetComponent<Image>().sprite;
            fit.aspectRatio = sprite.rect.width / sprite.rect.height;
            var ring = AddImageBox(badge,name,.72f,.79f,.92f,.998f,FromHex("FFF8E1"));
            ring.GetComponent<Image>().sprite = roundButton;
            AddImageBox(ring,"Red",.09f,.09f,.91f,.91f,FromHex("F62819")).GetComponent<Image>().sprite = roundButton;
            return ring.gameObject;
        }

        internal void RefreshHomeRewards()
        {
            if (visibleScreen != homeCanvas) return;
            dailyButton.gameObject.SetActive(game.DailyUnlocked);
            rankButton.gameObject.SetActive(game.RankUnlocked);
            passButton.gameObject.SetActive(game.PassUnlocked);
            RefreshFoodHome();
            UpdateEventBadge();
            dailyDot.SetActive(game.DailyRewardAvailable);
            passDot.SetActive(game.FirstClaimableStage() >= 0 || game.CanClaimBonusBank);
            if (game.IsSpeedAdPending || IsScreenTransitioning) return;
            foreach (var feature in featurePanels)
                if (feature.gameObject.activeSelf) return;
            ShowPendingEvent();
        }

        private void BuildSlimeCollection()
        {
            var overlay = NewRect("Slime collection overlay", contentArea);
            Stretch(overlay);
            var dim = AddImage(overlay, "Backdrop", new Color(.15f,.09f,.08f,.64f), false);
            Stretch(dim.rectTransform);
            dim.raycastTarget = true;
            var area = NewRect("Collection area", overlay);
            Place(area,.045f,.12f,.955f,.90f);
            var collectionGoldSlot = PopupGoldSlot(overlay);
            slimeCollection = RewardFrame(area, "Slime collection", "Slimes");
            AddFrameClose(slimeCollection, "Close collection");
            var viewport = AddImage(slimeCollection,"Slime cards",Color.clear,false);
            Place(viewport.rectTransform,.066f,.075f,.934f,.795f);
            viewport.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();
            var grid = NewRect("Collection rows",viewport.transform);
            Place(grid,0,-1f,1,1); // Six rows in total, three visible at a time.
            grid.pivot = Vector2.up;
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport.rectTransform;
            scroll.content = grid;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 35;
            var types = new (string Name, string Color)[] {
                ("Basic","86E9D1"), ("Rosebud","EB5252"), ("Honeycomb","FFAA49"),
                ("Sprout","B4E74F"), ("Cactus","53D677"),
                ("Fern Curl","51DCCE"), ("Blue Spiral","518BEF"),
                ("Amethyst Cap","AD65F0"), ("Bellflower","F266AF"),
                ("Pearl","DCE1E5"), ("Cocoa Pod","86502F")
            };
            for (int i = 0; i < types.Length; i++)
            {
                int species = i;
                float x = .079f + i % 2 * .43f;
                float top = .995f - i / 2 / 6f;
                var card = AddHomeSurface(grid, types[i].Name, x,top-.158f,x+.412f,top,HomeTone.White);
                var modelArea = NewRect("Preview area", card);
                Place(modelArea,.055f,.395f,.945f,.99f);
                var slime = new FlowSlimeView(modelArea,font,types[i].Name + " preview",false, collectionPreview: true);
                slime.SetSpecies(species, FromHex(types[i].Color), false);
                collectionSlimes.Add(slime);
                var label = AddText(card,"Name",types[i].Name,22,FontStyle.Bold,FromHex("71391D"),TextAnchor.MiddleCenter);
                Place(label.rectTransform,.02f,.295f,.98f,.465f);
                label.resizeTextForBestFit = true;
                label.resizeTextMaxSize = 22;
                if (species == 0) continue;
                var button = AddHomeControl(card, "Unlock status", null, "Watch Ads",
                    .13f,.075f,.87f,.29f,HomeTone.Lime, () =>
                    {
                        if (game.IsSpeedAdPending) return;
                        slimeFeedback.text = "Opening rewarded ad...";
                        game.UnlockSlime(species, RefreshSlimeCollection);
                    });
                var caption = button.GetComponentInChildren<Text>();
                Place(caption.rectTransform,.25f,.14f,.92f,.92f);
                caption.resizeTextMaxSize = 19;
                var adIcon = AddIcon(button.transform, "play", .08f,.21f,.26f,.85f);
                adIcon.preserveAspect = true;
                adIcon.raycastTarget = false;
                adIcon.color = caption.color;
                slimeActions[i] = button;
            }
            slimeFeedback = AddText(slimeCollection, "Ad feedback", "", 17, FontStyle.Bold,
                Color.white, TextAnchor.MiddleCenter);
            Place(slimeFeedback.rectTransform,.02f,-.084f,.98f,-.012f);
            var feedbackShadow = slimeFeedback.gameObject.AddComponent<Shadow>();
            feedbackShadow.effectColor = FromHex("522F22");
            feedbackShadow.effectDistance = new Vector2(1,-2);
            slimeFeedback.resizeTextForBestFit = true;
            slimeFeedback.resizeTextMinSize = 11;
            slimeFeedback.resizeTextMaxSize = 22;
            featurePanels.Add(overlay);
            overlay.gameObject.SetActive(false);
            AddHomeControl(home, "Slimes", "home-slimes", "Slimes", .78f,.405f,.96f,.495f,
                HomeTone.Blue, () => { RefreshSlimeCollection(null); OpenFeature(area, collectionGoldSlot); scroll.verticalNormalizedPosition = 1f; });
        }

        private void RefreshSlimeCollection(string error)
        {
            slimeFeedback.text = error ?? "Unlocked slimes appear at random in game.";
            for (int i = 1; i < slimeActions.Length; i++)
            {
                slimeActions[i].gameObject.SetActive(!game.OwnsSlime(i));
            }
        }

        private RectTransform AddFeaturePanel(string title, string icon, string subtitle)
        {
            var overlay = NewRect(title + " overlay", contentArea);
            Stretch(overlay);
            var dim = AddImage(overlay, "Backdrop", new Color(.16f, .09f, .17f, .66f), false);
            Stretch(dim.rectTransform);
            dim.raycastTarget = true;
            var tone = title == "Settings" || title == "Clear all data?" ? FromHex("A85443") : FromHex("246F80");
            var body = AddToyPanel(overlay, title, .08f, .28f, .92f, .73f, panel, tone);
            var label = AddPlaque(body, title, .085f, .815f, .915f, 1.06f, tone, 34);
            Place(label.rectTransform, .18f, .10f, .88f, .93f);
            var emblem = AddIcon(label.transform.parent, icon, .05f, .24f, .17f, .83f);
            if (icon != "gear") emblem.color = FromHex("FFE1A2");
            AddIconButton(body, "Button Close " + title, closeIcon, .85f, .825f, 1.01f, 1.045f, CloseFeatures);
            AddFeatureText(body, subtitle, .707f, .793f);
            featurePanels.Add(overlay);
            overlay.gameObject.SetActive(false);
            return body;
        }

        // Atlas coordinates use a top-left origin. Keep the bevels and corner radii at their native proportions.
        private void FramePart(RectTransform frame, Texture2D sheet, Rect source, float width, float height,
            float x, float y, bool mirror = false)
        {
            var part = AddImage(frame, "Frame detail", Color.white, false);
            Place(part.rectTransform, x / width, 1f - (y + source.height) / height,
                (x + source.width) / width, 1f - y / height);
            source.y = sheet.height - source.yMax;
            part.sprite = Sprite.Create(sheet, source, Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
            if (mirror) part.rectTransform.localScale = new Vector3(-1, 1, 1);
        }

        private RectTransform RewardFrame(RectTransform area, string name, string caption, bool footer = false)
        {
            var frame = NewRect(name, area);
            var fit = frame.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = 492f / 644f;
            // The atlas has a cutout for an old close icon. Mirror the clean side under the new X.
            var header = Resources.Load<Texture2D>("Flow/DailyFrame");
            var body = footer ? header : Resources.Load<Texture2D>("Flow/HeartShop");
            // Use the same side for the entire rail. The source's right rail is inset by 3 px.
            void Row(Texture2D sheet, int y, int height)
            {
                var half = new Rect(0, y, 246, height);
                FramePart(frame, sheet, half, 492, 644, 0, y);
                FramePart(frame, sheet, half, 492, 644, 246, y, mirror: true);
            }
            if (footer) Row(header, 0, 644);
            else
            {
                Row(header, 0, 320);
                Row(body, 320, 324);
            }
            var title = AddText(frame, "Title", caption, 44, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            Place(title.rectTransform, .16f, .864f, .84f, .977f);
            title.resizeTextForBestFit = true;
            title.resizeTextMaxSize = 44;
            var outline = title.gameObject.AddComponent<Outline>();
            outline.effectColor = FromHex("924516");
            outline.effectDistance = new Vector2(2,-2);
            return frame;
        }

        private FlowPressButton AddPopupButton(RectTransform parent, string name, Sprite sprite,
            float x, float y, float panelWidth, float panelHeight)
        {
            var hit = AddImage(parent, name, Color.clear, false);
            Place(hit.rectTransform, x/panelWidth, 1f-(y+sprite.rect.height)/panelHeight,
                (x+sprite.rect.width)/panelWidth, 1f-y/panelHeight);
            hit.raycastTarget = true;
            var face = AddImage(hit.transform, "Button face", Color.white, false);
            face.sprite = sprite;
            Stretch(face.rectTransform);
            face.rectTransform.pivot = new Vector2(.5f, 0f);
            var button = hit.gameObject.AddComponent<FlowPressButton>();
            button.Visual = face.rectTransform;
            button.targetGraphic = face;
            button.transition = Selectable.Transition.None;
            return button;
        }

        private readonly Action openLevelPicker;

        private Action BuildTestLevelPicker()
        {
            var body = AddFeaturePanel("Select level", "gear", "Enter a level from 1 to " + FlowLevelRepository.MaxLevel);
            Place(body, .12f, .37f, .88f, .72f);
            var input = AddLevelInput(body);
            Place((RectTransform)input.transform, .21f, .43f, .79f, .65f);
            input.textComponent.fontSize = 32;
            var feedback = AddText(body, "Level error", "", 18, FontStyle.Bold, FromHex("A52B1C"), TextAnchor.MiddleCenter);
            Place(feedback.rectTransform, .05f, .30f, .95f, .42f);
            input.onValueChanged.AddListener(_ => feedback.text = "");
            AddHomeControl(body, "Start selected level", null, "GO", .26f, .08f, .74f, .29f, HomeTone.Lime,
                () => PlayEnteredLevel(input, feedback));
            return () =>
            {
                input.SetTextWithoutNotify(game.LevelNumber.ToString());
                feedback.text = "";
                OpenFeature(body);
            };
        }

        private void AddTestSettingsButtons(RectTransform frame, RectTransform confirmation)
        {
            AddSettingsRow(frame, "Clear data", 0, () => OpenFeature(confirmation));
            AddSettingsRow(frame, "Select level", 1, openLevelPicker);
        }

        private RectTransform AddSettingsRow(RectTransform frame, string title, int row, Action action)
        {
            var label = AddButton(frame, title, .30f, 0, .70f, 0, action);
            var button = (RectTransform)label.transform.parent;
            button.offsetMin = new Vector2(0, -76 - row * 72);
            button.offsetMax = new Vector2(0, -16 - row * 72);
            return button;
        }

        private RectTransform BuildSettings(RectTransform overlay, bool inGame, Action close)
        {
            var slot = NewRect("Settings area", overlay);
            Place(slot, .19f, inGame ? .50f : .58f, .81f, .97f);
            var frame = NewRect("Settings", slot);
            float height = inGame ? 708f : 405f;
            var fit = frame.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = 600f / height;
            var art = settingsArt[0].texture;
            FramePart(frame, art, new Rect(0, 0, 450, 160), 600, height, 0, 0);
            FramePart(frame, art, new Rect(0, 0, 150, 160), 600, height, 450, 0, mirror: true);
            var lower = new Rect(0, 708 - height + 160, 300, height - 160);
            FramePart(frame, art, lower, 600, height, 0, 160);
            FramePart(frame, art, lower, 600, height, 300, 160, mirror: true);

            FlowPressButton Control(string name, Sprite art, float x, float y, Action action, Func<bool> enabled = null)
            {
                var button = AddPopupButton(frame, name, art, x,y,605,height);
                if (enabled != null)
                    refreshSettings += () => button.targetGraphic.color = enabled() ? Color.white : new Color(.45f,.45f,.47f);
                button.onClick.AddListener(() => { action(); refreshSettings(); game.Audio.Play(FlowAudio.Cue.Tap); });
                return button;
            }
            AddIconButton(frame, "Close", closeIcon, 507f / 605f, 1f - 139f / height, 1f, 1f - 35f / height, close);
            Control("Sound",settingsArt[0],83,179,() => game.Audio.SetEffects(!game.Audio.EffectsEnabled), () => game.Audio.EffectsEnabled);
            Control("Music",settingsArt[1],234,179,() => game.Audio.SetMusic(!game.Audio.MusicEnabled), () => game.Audio.MusicEnabled);
            bool Vibrates() => PlayerPrefs.GetInt("FLow.Vibration",1) != 0;
            Control("Vibration",settingsArt[2],397,179,() => { PlayerPrefs.SetInt("FLow.Vibration",Vibrates() ? 0 : 1); PlayerPrefs.Save(); }, Vibrates);
            if (inGame)
            {
                var confirm=AddImageBox(frame,"Gun confirmation",.15f,.485f,.85f,.555f,FromHex("71402B"));
                confirm.GetComponent<Image>().raycastTarget=true;
                var label=SpeedCaption(confirm,"",22,.02f,0,.98f,1);
                bool AskGun()=>PlayerPrefs.GetInt("FLow.BoosterConfirm",0)!=0;
                void UpdateGunSetting()=>label.text="Confirm Gun Blaster: "+(AskGun()?"On":"Off");
                UpdateGunSetting();
                confirm.gameObject.AddComponent<Button>().onClick.AddListener(()=>
                {
                    PlayerPrefs.SetInt("FLow.BoosterConfirm",AskGun()?0:1);
                    PlayerPrefs.Save();
                    UpdateGunSetting();
                });
                var replay = (RectTransform)Control("Replay",popupArt[(int)PopupFace.Replay],154,376,()=>ConfirmEventExit(game.ReturnHome,game.Restart)).transform;
                var replayMin = replay.anchorMin;
                var replayMax = replay.anchorMax;
                var goHome = Control("Home",popupArt[(int)PopupFace.Home],157,508,
                    () => { if (game.HomeUnlocked) RequestHome(); });
                refreshSettings += () =>
                {
                    goHome.gameObject.SetActive(game.HomeUnlocked);
                    var offset = game.HomeUnlocked ? Vector2.zero : Vector2.down * (66f / height);
                    replay.anchorMin = replayMin + offset;
                    replay.anchorMax = replayMax + offset;
                };
            }
            refreshSettings();
            return frame;
        }

        private void AddFeatureText(RectTransform parent, string text, float bottom, float top)
        {
            var label = AddText(parent, "Description", text, 20, FontStyle.Normal, secondary, TextAnchor.MiddleCenter);
            Place(label.rectTransform, .08f, bottom, .92f, top);
        }

        private RectTransform PopupGoldSlot(RectTransform overlay, RectTransform original = null)
        {
            original ??= homeGoldSlot;
            var slot = NewRect("Reward gold slot", overlay);
            slot.anchorMin = original.anchorMin;
            slot.anchorMax = original.anchorMax;
            slot.offsetMin = original.offsetMin;
            slot.offsetMax = original.offsetMax;
            return slot;
        }

        private RectTransform GoldFrame => (RectTransform)(visibleScreen == gameCanvas ? gameGold : homeGold).transform.parent;

        private sealed class GoldFlight
        {
            public RectTransform Coin;
            public Vector2 Start, Scatter;
            public float Time;
            public int Amount;
        }

        private readonly List<GoldFlight> flyingGold = new List<GoldFlight>();
        private readonly Stack<GoldFlight> spareGold = new Stack<GoldFlight>();
        private int pendingGold;
        private int displayedGold = -1;

        private void RefreshGold()
        {
            // The reward has already been saved. Only the visible count waits for the coins.
            int waiting = pendingGold + heldFoodGold;
            if (visibleScreen == gameCanvas && game.IsSuccess && !outcomeOverlay.gameObject.activeSelf)
                waiting += game.WinGoldGranted + game.FoodWinGold;
            int balance = Math.Max(0, game.DisplayGold - waiting);
            if (displayedGold == balance) return;
            displayedGold = balance;
            homeGold.text = gameGold.text = balance.ToString();
        }

        private void FlyGold(RectTransform source, int amount, bool alreadyShown = false, float delay = 0f,
            RectTransform layer = null)
        {
            if (amount <= 0) return;
            layer ??= contentArea;
            Canvas.ForceUpdateCanvases();
            Vector2 start = contentArea.InverseTransformPoint(source.TransformPoint(source.rect.center));
            int count = Math.Min(amount, 10);
            // A season can end offline, before the player opens the summary.
            int toCount = alreadyShown ? 0 : amount;
            for (int i = 0; i < count; i++)
            {
                GoldFlight flight;
                if (spareGold.Count > 0) flight = spareGold.Pop();
                else
                {
                    var coin = AddIcon(layer, "coin", .5f, .5f, .5f, .5f);
                    coin.rectTransform.sizeDelta = new Vector2(54f, 54f);
                    flight = new GoldFlight { Coin = coin.rectTransform };
                }
                float angle = i * 2.4f;
                flight.Start = start;
                flight.Scatter = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (54f + 13f * (i % 3));
                flight.Time = -delay - .09f - i * .043f;
                flight.Amount = toCount / count + (i < toCount % count ? 1 : 0);
                if (flight.Coin.parent != layer) flight.Coin.SetParent(layer,false);
                flight.Coin.SetAsLastSibling();
                flight.Coin.gameObject.SetActive(false);
                flyingGold.Add(flight);
            }
            pendingGold += toCount;
            RefreshGold();
        }

        private void TickGoldFlights(float deltaTime)
        {
            if (flyingGold.Count == 0) return;
            var frame = GoldFrame;
            // Follow the emblem even when a popup closes or the viewport changes.
            Vector2 emblem = frame.rect.center + Vector2.left * (frame.rect.width * .325f);
            Vector2 target = contentArea.InverseTransformPoint(frame.TransformPoint(emblem));
            for (int i = flyingGold.Count - 1; i >= 0; i--)
            {
                var flight = flyingGold[i];
                flight.Time += deltaTime;
                if (flight.Time < 0f) continue;
                float t = Mathf.Clamp01((flight.Time - .15f) / .48f);
                if (t >= 1f)
                {
                    pendingGold -= flight.Amount;
                    flight.Coin.gameObject.SetActive(false);
                    spareGold.Push(flight);
                    flyingGold.RemoveAt(i);
                    continue;
                }

                var coin = flight.Coin;
                if (!coin.gameObject.activeSelf) coin.gameObject.SetActive(true);
                float burst = Mathf.SmoothStep(0f, 1f, flight.Time / .15f);
                Vector2 from = flight.Start + flight.Scatter * burst;
                float travel = t * t;
                float arc = 4f * travel * (1f - travel);
                coin.anchoredPosition = Vector2.Lerp(from, target, travel) + Vector2.up * (arc * 95f);
                coin.localScale = Vector3.one * ((.4f + .6f * burst) * (1f - .45f * travel));
                coin.localRotation = Quaternion.Euler(0f, 0f, flight.Scatter.x * (1f - travel));
            }
            RefreshGold();
        }

        private RectTransform leaveOverlay;
        private Text leavePenalty;
        private Image leaveHeart;
        private FlowSpinMesh leaveStreakWarn;

        private void BuildLeaveWarning()
        {
            leaveOverlay = NewRect("Leave warning", contentArea);
            Stretch(leaveOverlay);
            var shade = AddImage(leaveOverlay, "Dim", new Color(.14f,.07f,.10f,.7f), false);
            Stretch(shade.rectTransform);
            shade.raycastTarget = true;
            var area = NewRect("Leave area", leaveOverlay);
            Place(area, .0975f,.2386f,.9025f,.7983f);
            var panel = RewardFrame(area, "Leave level", "Leave Level?");
            // Flow2's 322 x 362 panel includes another 32 units above the rim for its title.
            panel.GetComponent<AspectRatioFitter>().aspectRatio = 322f / 394f;
            void Layout(RectTransform rect, float x, float y, float width, float height) =>
                Place(rect, x / 322f, 1f - (y + height) / 394f, (x + width) / 322f, 1f - y / 394f);
            leaveHeart = AddImage(panel, "Bandaged heart", Color.white, false);
            leaveHeart.sprite = LoadFlowSprite("LeaveHeart");
            leaveHeart.preserveAspect = true;
            Layout(leaveHeart.rectTransform,112,88,98,96);
            if (Resources.Load<TextAsset>("Flow/Events/StreakWarnx5") != null)
            {
                var warnRect = NewRect("FoodStreak warn", panel);
                Layout(warnRect, 56, 74, 210, 114);
                leaveStreakWarn = warnRect.gameObject.AddComponent<FlowSpinMesh>();
                warnRect.gameObject.SetActive(false);
            }
            Text Caption(Transform parent, string value, int size, float y, float height)
            {
                var text = AddText(parent, value, value, size, FontStyle.Bold, FromHex("652E0D"), TextAnchor.MiddleCenter);
                text.resizeTextForBestFit = true;
                text.resizeTextMaxSize = size;
                text.horizontalOverflow = HorizontalWrapMode.Wrap;
                Layout(text.rectTransform,27,y,268,height);
                return text;
            }
            leavePenalty = Caption(panel,"You will lose 1 heart!",40,190,42);
            Caption(panel,"Are you sure you want to leave?",27,233,30);
            void Cancel() => leaveOverlay.gameObject.SetActive(false);
            var close = AddIconButton(panel,"Close leave warning",closeIcon,0,0,1,1,Cancel);
            Layout((RectTransform)close.transform,286,18,36,36);
            close.targetGraphic.raycastPadding = Vector4.one * -10f;
            var art = LoadFlowSprite("LeaveButton");
            void Choice(string name, string caption, float x, float width, Action action)
            {
                var face = AddImage(panel,name,Color.white,false);
                face.sprite = art;
                Layout(face.rectTransform,x,293,width,54);
                AddPressButton(face,action);
                var label = AddText(face.transform,"Caption",caption,36,FontStyle.Bold,Color.white,TextAnchor.MiddleCenter);
                Place(label.rectTransform,.07f,.16f,.93f,.94f);
                label.resizeTextForBestFit = true;
                label.resizeTextMaxSize = 36;
                var stroke = label.gameObject.AddComponent<Outline>();
                stroke.effectColor = FromHex("20420C");
                stroke.effectDistance = new Vector2(2,-2);
            }
            Choice("Stay","Continue",26,132,Cancel);
            Choice("Leave","Home",183,98,game.ReturnHome);
            RegisterPopup(leaveOverlay, panel);
            leaveOverlay.gameObject.SetActive(false);
        }

        private void RequestHome()=>ConfirmEventExit(ConfirmHomePenalty,ConfirmHomePenalty);

        private void ConfirmHomePenalty()
        {
            if (game.ClimbLoss==0 && !game.LeavingCostsHeart && !game.LeavingBreaksStreak) { game.ReturnHome(); return; }
            leavePenalty.text = !game.LeavingBreaksStreak ? "You will lose 1 heart!" :
                game.LeavingCostsHeart ? "Lose 1 heart and your streak!" : "Your streak will reset!";
            if(game.ClimbLoss>0)
            {
                string other=(game.LeavingCostsHeart?"1 heart + ":"")+(game.LeavingBreaksStreak?"streak + ":"");
                leavePenalty.text="Lose "+other+game.ClimbLoss+" climb pts?";
            }
            string warnClip = game.LeavingBreaksStreak ? game.FoodStreakWarnClip : null;
            bool showStreakSpine = leaveStreakWarn != null && warnClip != null;
            if (leaveHeart != null) leaveHeart.gameObject.SetActive(!showStreakSpine);
            if (leaveStreakWarn != null)
            {
                leaveStreakWarn.gameObject.SetActive(showStreakSpine);
                if (showStreakSpine) leaveStreakWarn.Clip("Flow/Events/StreakWarn", warnClip, 520f);
            }
            SetPaused(false);
            leaveOverlay.gameObject.SetActive(true);
            PlayPopup(leaveOverlay);
        }

        private readonly Dictionary<Transform, RectTransform> popupBodies = new Dictionary<Transform, RectTransform>();
        private readonly List<(RectTransform Body, CanvasGroup Group, float Age)> entrances =
            new List<(RectTransform, CanvasGroup, float)>();
        private RectTransform homeAvatar;
        private int iconPhase;
        private Action<float> tickGifts;

        private void RegisterPopup(Transform overlay, RectTransform body) => popupBodies[overlay] = body;

        private void PlayPopup(Transform overlay)
        {
            var body = popupBodies[overlay];
            if (!body.TryGetComponent<CanvasGroup>(out var group))
                group = body.gameObject.AddComponent<CanvasGroup>();
            for (int i = entrances.Count - 1; i >= 0; i--)
                if (entrances[i].Body == body) entrances.RemoveAt(i);
            group.alpha = .15f;
            body.localScale = Vector3.one * .84f;
            entrances.Add((body, group, 0));
        }

        private void TickPopupMotion(float dt)
        {
            for (int i = entrances.Count - 1; i >= 0; i--)
            {
                var (body, group, age) = entrances[i];
                age += dt;
                float t = body.gameObject.activeInHierarchy ? Mathf.Clamp01(age / .26f) : 1f;
                group.alpha = Mathf.Clamp01(.15f + t * 2f);
                float scale = t < .64f ? Mathf.SmoothStep(.84f, 1.035f, t / .64f)
                    : Mathf.SmoothStep(1.035f, 1f, (t - .64f) / .36f);
                body.localScale = Vector3.one * scale;
                if (t >= 1f) entrances.RemoveAt(i);
                else entrances[i] = (body, group, age);
            }
            float time = Time.unscaledTime;
            if (homeAvatar && home.gameObject.activeInHierarchy)
                homeAvatar.localScale = Vector3.one * (1f + .032f * Mathf.Sin(time * 2.2f));
            tickGifts?.Invoke(time);
            tickVideos?.Invoke(time);
        }

        private void MoveGameGold(RectTransform slot)
        {
            gameGold.transform.parent.SetParent(slot, false);
            // A popup replaces Speed, including its timer and touch target.
            speedButton.SetActive(slot == gameGoldSlot && game.SpeedUnlocked);
            Place(levelText.rectTransform, .23f, .938f, slot == gameGoldSlot ? .77f : .57f, .991f);
        }

        private void OpenFeature(RectTransform body, RectTransform goldSlot = null)
        {
            CloseFeatures();
            body.parent.gameObject.SetActive(true);
            if (!popupBodies.ContainsKey(body.parent)) RegisterPopup(body.parent, body);
            PlayPopup(body.parent);
            if (goldSlot != null)
            {
                if (visibleScreen == gameCanvas) MoveGameGold(goldSlot);
                else GoldFrame.SetParent(goldSlot, false);
                RefreshGold();
            }
        }

        private void CloseFeatures()
        {
            if (game.IsSpeedAdPending) return;
            StopAlbumPage();
            waitingAlbumShow=false;
            if (ShopBooster.HasValue) levelText.enabled = true;
            ShopBooster = null;
            tickDaily = null;
            leaveOverlay.gameObject.SetActive(false);
            homeGold.transform.parent.SetParent(homeGoldSlot, false);
            MoveGameGold(gameGoldSlot);
            foreach (var feature in featurePanels) feature.gameObject.SetActive(false);
            if (visibleScreen == homeCanvas) game.Audio.PlayMusic(false);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        private RectTransform AddCounterFrame(Transform parent, string name, string asset, float left)
        {
            var slot = NewRect(name + " slot", parent);
            Place(slot, left, HeaderCenter - .027f, left + CounterWidth, HeaderCenter + .027f);
            var frame = AddImage(slot, name, Color.white, false);
            var texture = Resources.Load<Texture2D>("Flow/" + asset);
            frame.sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f,.5f));
            var fit = frame.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = 540f / 204f;
            return frame.rectTransform;
        }

        private RectTransform AddHeartCounter(Transform parent, string name, out Text count, out Text refill)
        {
            var frame = AddCounterFrame(parent, name, "HeartCounter", HeartLeft);
            count = AddText(frame, "Heart count", "", 35, FontStyle.Bold, FromHex("FFF1BC"), TextAnchor.MiddleCenter);
            Place(count.rectTransform, .02f, .32f, .32f, .91f);
            count.resizeTextForBestFit = true;
            count.resizeTextMinSize = 7;
            count.resizeTextMaxSize = 35;
            var outline = count.gameObject.AddComponent<Outline>();
            outline.effectColor = FromHex("74230E");
            outline.effectDistance = new Vector2(1, -1);
            refill = AddText(frame, "Heart refill status", "", 27, FontStyle.Bold, FromHex("163857"), TextAnchor.MiddleCenter);
            Place(refill.rectTransform, .41f, .24f, .94f, .80f);
            refill.resizeTextForBestFit = true;
            refill.resizeTextMinSize = 7;
            refill.resizeTextMaxSize = 27;
            return frame;
        }

        private Text AddGoldCounter(RectTransform parent)
        {
            var frame = AddCounterFrame(parent, "Gold counter", "GoldCounter", GoldLeft);
            const int size = 22;
            var balance = AddText(frame.transform, "Gold balance", "", size, FontStyle.Bold, FromHex("66300F"), TextAnchor.MiddleCenter);
            balance.resizeTextForBestFit = true;
            balance.resizeTextMinSize = 9;
            balance.resizeTextMaxSize = size;
            Place(balance.rectTransform, .36f,.25f,.95f,.86f);
            return balance;
        }

        private RectTransform AddHomeSurface(Transform parent, string name, float left, float bottom, float right, float top, HomeTone tone)
        {
            var surface = AddImage(parent, name, Color.white, false);
            surface.sprite = homeSkins[(int)tone];
            surface.type = Image.Type.Sliced;
            Place(surface.rectTransform, left, bottom, right, top);
            return surface.rectTransform;
        }

        internal void OpenHeartShop()
        {
            heartShopClose.gameObject.SetActive(game.HomeUnlocked);
            heartFeedback.text = "";
            OpenFeature((RectTransform)heartShop.parent, heartGoldSlot);
            game.RefreshHeartDisplay(true);
        }

        private void ClaimHeart(bool withAd)
        {
            heartFeedback.text = withAd ? "Opening ad..." : "";
            game.GetHeart(withAd, message =>
            {
                heartFeedback.text = message;
                game.RefreshHeartDisplay(true);
            });
            game.RefreshHeartDisplay(true);
        }

        internal void RefreshHearts(int count, int seconds)
        {
            RefreshHomeRewards();
            string timer = seconds > 0 ? (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00") : "";
            long infinite = game.DisplayInfiniteSeconds;
            homeHearts.text = infinite > 0 ? "INF" : count.ToString();
            homeHearts.resizeTextMaxSize = infinite > 0 ? 25 : 35;
            heartRefillStatus.text = infinite > 0 ? ((infinite + 59) / 60) + "m" : seconds == 0 ? "FULL" : timer;
            if (ShopBooster.HasValue)
            {
                shopHearts.text = homeHearts.text;
                shopHearts.resizeTextMaxSize = homeHearts.resizeTextMaxSize;
                shopRefill.text = heartRefillStatus.text;
            }
            if (!heartShop.gameObject.activeInHierarchy) return;
            RefreshGold();
            string status = infinite > 0 ? "Infinite hearts · " + heartRefillStatus.text :
                seconds == 0 ? "Hearts are full" : "Next heart in " + timer;
            heartSummary.text = count + " / " + game.HeartLimit + "\n" + status;
            bool available = seconds > 0 && !game.IsSpeedAdPending;
            buyHeart.interactable = available;
            watchHeartAd.interactable = available;
        }

        private FlowPressButton AddPressButton(Image image, Action action)
        {
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<FlowPressButton>();
            button.targetGraphic = image;
            button.onClick.AddListener(() =>
            {
                game.Audio.Play(FlowAudio.Cue.Tap);
                action();
            });
            return button;
        }

        private void AddBackButton(Transform parent, Action action)
        {
            AddIconButton(parent, "Button Back", LoadFlowSprite("Back"), .06f, HomeHeaderBottom,
                .06f + HomeSettingsWidth, HomeHeaderTop, action);
        }

        private Sprite homeBadgeTop, homeBadgeEnd;

        // Use the Slimes artwork's 218 x 210 layout, with replaceable art and caption.
        private RectTransform HomeBadgeFrame(RectTransform badge, string captionId, bool roundFrame = true)
        {
            if (!homeBadgeTop)
            {
                var sheet = Resources.Load<Texture2D>("Flow/HomeSlimes");
                homeBadgeTop = Sprite.Create(sheet,new Rect(0,59,218,151),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
                homeBadgeEnd = Sprite.Create(sheet,new Rect(0,0,45,59),Vector2.one*.5f,160,0,
                    SpriteMeshType.FullRect,new Vector4(23,0,0,0));
            }
            var fit = badge.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = 218f/210f;
            if (roundFrame)
            {
                var frame = AddImage(badge,"Home badge rim",Color.white,false);
                frame.sprite = homeBadgeTop;
                Place(frame.rectTransform,0,59f/210f,1,1);
                var interior = AddImage(badge,"Blue face",FromHex("079AF5"),false);
                interior.sprite = FlowSlimeView.CircleSprite;
                Place(interior.rectTransform,39f/218f,57f/210f,176f/218f,195f/210f);
            }
            var plate = NewRect(captionId,badge);
            Place(plate,0,0,1,59f/210f);
            for(int side=0;side<2;side++)
            {
                var half = AddImage(plate,"Caption edge",Color.white,false);
                half.sprite = homeBadgeEnd;
                half.type = Image.Type.Sliced;
                Place(half.rectTransform,side*.5f,0,(side+1)*.5f,1);
                if(side==1) half.rectTransform.localScale = new Vector3(-1,1,1);
            }
            return plate;
        }

        private static void ConfigureHomeIcon(FlowPressButton button)
        {
            button.Timing = FlowPressButton.TapTiming.HomeIcon;
            button.transition = Selectable.Transition.None;
        }

        private Button AddHomeControl(Transform parent, string name, string icon, string caption,
            float left, float bottom, float right, float top, HomeTone tone, Action action)
        {
            string badge = parent == home ? icon switch
            {
                "gift" => "HomeDaily", "home-trophy" => "HomeRank",
                "home-ticket" => "HomePass", "home-slimes" => "HomeSlimes", _ => null
            } : null;
            var surface = badge == null ? AddHomeSurface(parent, name, left, bottom, right, top, tone)
                : AddImage(parent, name, Color.white, false).rectTransform;
            if (badge != null)
            {
                Place(surface, left, bottom, right, top);
                var art = Resources.Load<Texture2D>("Flow/" + badge);
                var graphic = surface.GetComponent<Image>();
                graphic.sprite = Sprite.Create(art, new Rect(0, 0, art.width, art.height), new Vector2(.5f, .5f));
                graphic.preserveAspect = true;
            }
            var button = AddPressButton(surface.GetComponent<Image>(), action);
            if (badge != null)
            {
                ConfigureHomeIcon(button);
                surface.gameObject.AddComponent<FlowHomeIcon>().Bind(++iconPhase * 1.7f);
                return button;
            }
            Color ink = FromHex(tone switch
            {
                HomeTone.Violet => "581B99",
                HomeTone.Orange => "943208",
                HomeTone.Lime => "336900",
                _ => "084F98"
            });
            if (icon != null)
                AddIcon(surface, icon, .18f, caption.Length > 0 ? .42f : .21f, .82f, .88f).color = ink;
            if (caption.Length == 0) return button;
            var label = AddText(surface, "Caption", caption, 27, FontStyle.Bold, ink, TextAnchor.MiddleCenter);
            Place(label.rectTransform, .065f, .17f, .935f, icon == null ? .92f : .48f);
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 10;
            label.resizeTextMaxSize = 27;
            return button;
        }

        private Button AddFrameClose(RectTransform frame, string name)
        {
            // Shared 492 x 644 frame, including the original close button's touch area.
            return AddIconButton(frame, name, closeIcon, 419f / 492f, 1f - 124f / 644f, 1f, 1f - 30f / 644f, () =>
            {
                CloseFeatures();
                AdvanceHomeFlowAfterDismiss();
            });
        }

        private Button AddIconButton(Transform parent, string label, Sprite icon, float x0, float y0, float x1, float y1,
            Action action)
        {
            var image = AddImage(parent, label, Color.white, false);
            image.sprite = icon;
            image.preserveAspect = true;
            Place(image.rectTransform, x0, y0, x1, y1);
            return AddPressButton(image, action);
        }

        private Image AddIcon(Transform parent, string icon, float x0, float y0, float x1, float y1)
        {
            if (!featureIcons.TryGetValue(icon, out var sprite))
            {
                sprite = icon switch
                {
                    "coin" => LoadGoldCoin(),
                    "gear" => settingsIcon,
                    _ => BuildSmoothIcon(icon)
                };
                featureIcons.Add(icon, sprite);
            }
            var image = AddImage(parent, icon + " icon", icon == "coin" || icon == "gear" ? Color.white : accent, false);
            image.sprite = sprite;
            image.preserveAspect = true;
            Place(image.rectTransform, x0, y0, x1, y1);
            return image;
        }

        private Sprite LoadGoldCoin()
        {
            var texture = Resources.Load<Texture2D>("Flow/GoldCoin");
            if (texture == null) return roundButton;
            return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f));
        }

        private static Sprite BuildSmoothIcon(string icon)
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Bilinear };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var p = new Vector2((x + .5f) / size * 2f - 1f, (y + .5f) / size * 2f - 1f);
                float Disc(float cx, float cy, float radius) => Vector2.Distance(p, new Vector2(cx, cy)) - radius;
                float Box(float cx, float cy, float wx, float hy, float radius)
                {
                    var q = new Vector2(Mathf.Abs(p.x - cx) - wx + radius, Mathf.Abs(p.y - cy) - hy + radius);
                    return new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude
                        + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
                }
                float Stroke(float x0, float y0, float x1, float y1, float width)
                {
                    var start = new Vector2(x0, y0);
                    var edge = new Vector2(x1, y1) - start;
                    return Vector2.Distance(p, start + edge * Mathf.Clamp01(Vector2.Dot(p - start, edge) / edge.sqrMagnitude)) - width;
                }

                float d;
                switch (icon)
                {
                    case "key":
                        d = Mathf.Min(Mathf.Abs(Disc(-.24f, .32f, .29f)) - .10f,
                            Mathf.Min(Stroke(-.04f, .10f, .61f, -.56f, .11f), Stroke(.38f, -.34f, .60f, -.11f, .09f)));
                        break;
                    case "ice-crack":
                        d = Mathf.Min(Stroke(-.63f, .72f, -.08f, .14f, .055f),
                            Mathf.Min(Stroke(-.08f, .14f, .51f, -.63f, .055f), Stroke(-.08f, .14f, .53f, .55f, .055f)));
                        break;
                    case "snowflake":
                        d = Mathf.Min(Stroke(0f, -.77f, 0f, .77f, .075f),
                            Mathf.Min(Stroke(-.64f, -.39f, .64f, .39f, .075f), Stroke(-.64f, .39f, .64f, -.39f, .075f)));
                        break;
                    case "swap-arrow":
                        d = Mathf.Min(Stroke(-.7f, .27f, .57f, .27f, .11f),
                            Mathf.Max(Mathf.Abs(p.y - .27f) + .66f * (p.x - .65f), .15f - p.x));
                        break;
                    case "gift":
                        d = Mathf.Min(Mathf.Max(Box(0f, -.26f, .59f, .46f, .11f), .07f - Mathf.Abs(p.x)),
                            Mathf.Min(Box(0f, .17f, .68f, .14f, .08f),
                                Mathf.Min(Stroke(-.12f, .29f, -.46f, .59f, .12f), Stroke(.12f, .29f, .46f, .59f, .12f))));
                        break;
                    case "home-trophy":
                        float handles = Mathf.Abs(new Vector2(Mathf.Abs(p.x) - .47f, p.y - .24f).magnitude - .24f) - .075f;
                        float bowl = Mathf.Max(Disc(0f, .44f, .49f), p.y - .53f);
                        d = Mathf.Min(Mathf.Min(bowl, handles), Mathf.Min(Stroke(0f, -.48f, 0f, .04f, .09f),
                            Box(0f, -.54f, .36f, .09f, .055f)));
                        break;
                    case "heart":
                        float hx = Mathf.Abs(p.x);
                        d = Mathf.Max(hx - (.68f + p.y) * .83f, p.y - .21f);
                        d = Mathf.Min(d, new Vector2(hx - .32f, p.y - .28f).magnitude - .40f);
                        break;
                    case "home-ticket":
                        d = Mathf.Max(Box(0f, 0f, .80f, .49f, .14f),
                            -Mathf.Min(Disc(-.80f, 0f, .16f), Disc(.80f, 0f, .16f)));
                        float sparkle = Mathf.Sqrt(Mathf.Abs(p.x + .18f)) + Mathf.Sqrt(Mathf.Abs(p.y));
                        d = Mathf.Max(d, (.62f - sparkle) * .45f);
                        d = Mathf.Max(d, -Mathf.Min(Disc(.43f, .28f, .055f),
                            Mathf.Min(Disc(.43f, 0f, .055f), Disc(.43f, -.28f, .055f))));
                        break;
                    case "trophy":
                        d = Mathf.Min(Box(0f, .31f, .47f, .39f, .23f), Mathf.Min(Stroke(0f, -.45f, 0f, .04f, .12f),
                            Stroke(-.32f, -.51f, .32f, -.51f, .10f)));
                        break;
                    case "pass":
                        d = Mathf.Max(Box(0f, 0f, .74f, .50f, .17f),
                            -Mathf.Min(Disc(-.74f, 0f, .16f), Disc(.74f, 0f, .16f)));
                        break;
                    case "play":
                        d = Mathf.Max(-p.x - .33f, Mathf.Abs(p.y) + .68f * (p.x - .62f));
                        break;
                    case "slot":
                        d = Mathf.Min(Stroke(-.49f, 0f, .49f, 0f, .16f), Stroke(0f, -.49f, 0f, .49f, .16f));
                        break;
                    case "blast":
                        d = Mathf.Min(Stroke(-.7f, 0, .7f, 0, .1f), Stroke(0, -.7f, 0, .7f, .1f));
                        d = Mathf.Min(d, Mathf.Min(Stroke(-.45f, -.45f, .45f, .45f, .09f), Stroke(.45f, -.45f, -.45f, .45f, .09f)));
                        break;
                    case "candy":
                        d = Mathf.Min(Disc(0f, 0f, .42f), Mathf.Min(
                            Stroke(-.34f, .18f, -.70f, .39f, .13f), Stroke(.34f, -.18f, .70f, -.39f, .13f)));
                        break;
                    case "pause":
                        d = Mathf.Min(Box(-.28f, 0f, .13f, .57f, .085f), Box(.28f, 0f, .13f, .57f, .085f));
                        break;
                    case "speed":
                        d = Mathf.Min(Mathf.Abs(Disc(0f, 0f, .65f)) - .09f, Stroke(0f, -.06f, .32f, .41f, .10f));
                        break;
                    case "left":
                    case "right":
                        float direction = icon == "right" ? 1f : -1f;
                        d = Mathf.Min(Stroke(-.64f, 0f, .60f, 0f, .105f),
                            Mathf.Min(Stroke(.12f * direction, .43f, .60f * direction, 0f, .105f),
                                Stroke(.12f * direction, -.43f, .60f * direction, 0f, .105f)));
                        break;
                    default:
                        d = Mathf.Min(Stroke(-.42f, -.42f, .42f, .42f, .13f), Stroke(-.42f, .42f, .42f, -.42f, .13f));
                        break;
                }
                pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(.5f - d * size * .5f));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f));
        }

        public void RefreshViewport()
        {
            float gap = BoardCaveGapPixels / Mathf.Max(.01f, canvas.scaleFactor) + BoardShadowDepth;
            if (!Mathf.Approximately(boardSlot.offsetMin.y, gap))
                boardSlot.offsetMin = new Vector2(0f, gap);
            var safe = Screen.safeArea;
            float bottom = Mathf.Max(safe.yMin, AdBannerHeightPixels);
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

        internal void DestroyCanvas()
        {
            canvas.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(canvas.gameObject);
        }

        public void ShowHome()
        {
            if (visibleScreen != homeCanvas) ResetHomeFlowEntry();
            CloseFeatures();
            SetPaused(false);
            SwitchScreen(homeCanvas);
            game.RefreshHeartDisplay(true);
            game.Audio.PlayMusic(false);
            refreshSettings();
            RefreshGold();
            UpdateEventBadge();
            homeLevel.text = "Level " + game.LevelNumber;
            if (game.TestMode)
            {
                levelInput.SetTextWithoutNotify(game.LevelNumber.ToString());
                homeFeedback.text = "";
            }
        }

        public void ShowGame()
        {
            ResetHomeFlowEntry();
            ResetTutorials();
            CloseFeatures();
            refreshSettings();
            SwitchScreen(gameCanvas);
            game.Audio.PlayMusic(true);
            SetPaused(false);
            boardSlot.gameObject.SetActive(false);
            boardImage.enabled = false;
            keyMarkers.gameObject.SetActive(false);
            cookieMarkers.gameObject.SetActive(false);
        }

        private void SwitchScreen(CanvasGroup incoming)
        {
            if (visibleScreen == incoming) return;
            homeSky.enabled = incoming == homeCanvas;
            passBackground.enabled = incoming == passCanvas;
            if (visibleScreen == null)
            {
                visibleScreen = incoming;
                home.gameObject.SetActive(incoming == homeCanvas);
                gameScreen.gameObject.SetActive(incoming == gameCanvas);
                return;
            }

            outgoingScreen = visibleScreen;
            // Finish reward flights at the Home counter even if the pass closes mid-flight.
            if (outgoingScreen == passCanvas)
                foreach (var flight in flyingGold) flight.Coin.SetParent(contentArea, false);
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
            TickPopupMotion(deltaTime);
            TickTutorial(deltaTime);
            tickPass?.Invoke();
            tickDaily?.Invoke(deltaTime);
            TickFoodStreak();
            TickLiveEvents();
            TickGoldFlights(deltaTime);
            if (outcomeOverlay.gameObject.activeInHierarchy) TickVictory(deltaTime);
            if (slimeCollection.gameObject.activeInHierarchy)
                foreach (var slime in collectionSlimes) slime.Tick(Time.unscaledTime * .78f);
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
            RefreshHomeRewards();
        }

        private void SetPaused(bool paused)
        {
            pauseOverlay.gameObject.SetActive(paused);
            if (paused) PlayPopup(pauseOverlay);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        public void ShowBoard(FlowBoard newBoard)
        {
            boardImage.enabled = true;
            keyMarkers.gameObject.SetActive(true);
            cookieMarkers.gameObject.SetActive(true);
            ResetSlimeAnimations();
            board = newBoard;
            displayPalette = newBoard == null ? null : BuildDisplayPalette(newBoard.Palette);
            DestroyChildren(keyMarkers);
            DestroyChildren(cookieMarkers);
            areaCounters.Clear();
            bigCounters.Clear();
            if (boardTexture != null) UnityEngine.Object.Destroy(boardTexture);
            if (newBoard == null) { boardImage.texture = null; return; }
            if (pixelProfile == null)
            {
                var profile = Resources.Load<TextAsset>("Flow/PixelProfile");
                if (profile != null && profile.bytes.Length == 2 * TilePixels * (TilePixels + TileFrontHeight))
                    pixelProfile = profile.bytes;
            }
            int textureHeight = board.Height * TilePixels + TileFrontHeight + TileShadowDepth;
            boardTexture = new Texture2D(board.Width * TilePixels, textureHeight, TextureFormat.RGBA32, false);
            boardTexture.filterMode = FilterMode.Bilinear;
            boardTexture.wrapMode = TextureWrapMode.Clamp;
            RedrawBoardPixels();
            boardImage.texture = boardTexture;
            CaptureVictoryPicture();
            float framedWidth = board.Width + 2f;
            float framedHeight = textureHeight / (float)TilePixels + 2f;
            float insetX = 1f / framedWidth;
            float insetY = 1f / framedHeight;
            boardFrame.aspectRatio = framedWidth / framedHeight;
            Place(boardImage.rectTransform, insetX, insetY, 1f - insetX, 1f - insetY);
            Place(boardGrid, 0f, TileShadowDepth / (float)textureHeight, 1f, 1f - TileFrontHeight / (float)textureHeight);
            boardSlot.gameObject.SetActive(true);
            CreateBoardCounters();
        }

        public void PaintCell(PixelCell cell)
        {
            if (boardTexture == null || cell == null) return;
            // Each tile can change its neighbors and projects into the row above.
            for (int y = cell.Y - 2; y <= cell.Y + 1; y++)
                DrawTile(board.CellAt(cell.X, y), cell.X, y);
            for (int y = cell.Y - 1; y <= cell.Y + 1; y++)
            {
                DrawTile(board.CellAt(cell.X - 1, y), cell.X - 1, y);
                DrawTile(board.CellAt(cell.X + 1, y), cell.X + 1, y);
            }
            if (cell.Kind == "KeyTopBlockDef") RefreshKeyMarkers();
        }

        public void FlushBoard() { if (boardTexture != null) boardTexture.Apply(false, false); }

        public void RedrawBoardPixels()
        {
            courierRoutes = null;
            if (boardTexture == null || board == null) return;
            for (int y = -1; y <= board.Height; y++)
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
            if (board == null || boardTexture == null || x < 0 || y < -1 || x >= board.Width || y > board.Height) return;
            int rows = y == -1 ? TileFrontHeight : y == board.Height ? TileShadowDepth : TilePixels;
            var pixels = new Color32[TilePixels * rows];
            Array.Fill(pixels, (Color32)boardSurface);
            if ((cell == null || cell.IsCleared) && HasVisibleTile(x, y - 1))
            {
                bool joinsLeft = HasVisibleTile(x - 1, y - 1) && !HasVisibleTile(x - 1, y);
                bool joinsRight = HasVisibleTile(x + 1, y - 1) && !HasVisibleTile(x + 1, y);
                Color shadowColor = FromHex("6A4838");
                for (int row = 0; row < TileShadowDepth; row++)
                {
                    float opacity = .16f * (1f - row / (float)TileShadowDepth);
                    int start = (rows - 1 - row) * TilePixels;
                    for (int px = 0; px < TilePixels; px++)
                    {
                        float leftFade = joinsLeft ? 1f : Mathf.Clamp01((px + 1f) / TileShadowDepth);
                        float rightFade = joinsRight ? 1f : Mathf.Clamp01((TilePixels - px) / (float)TileShadowDepth);
                        float edge = Mathf.Min(leftFade, rightFade);
                        pixels[start + px] = Color.Lerp(boardSurface, shadowColor, opacity * edge);
                    }
                }
            }
            DrawTileLayer(pixels, cell, 0);
            DrawTileLayer(pixels, board.CellAt(x, y + 1), -TilePixels);
            int textureY = y == board.Height ? 0 : TileShadowDepth + (board.Height - y - 1) * TilePixels;
            boardTexture.SetPixels32(x * TilePixels, textureY, TilePixels, rows, pixels);
        }

        // Orthographic projection of Block_Scale, sampled bottom-up at 4x4 samples per pixel.
        // Each pair stores silhouette coverage and diffuse brightness, independent of palette.
        private byte[] pixelProfile;

        private void DrawNormalPixel(Color32[] pixels, int offsetY, Color color)
        {
            int rows = Mathf.Min(pixels.Length / TilePixels, TilePixels + TileFrontHeight + offsetY);
            int sample = -offsetY * TilePixels * 2;
            for (int i = 0; i < rows * TilePixels; i++, sample += 2)
            {
                byte coverage = pixelProfile[sample];
                if (coverage == 0) continue;
                float light = pixelProfile[sample + 1] / 255f;
                var shaded = new Color(color.r * light, color.g * light, color.b * light, color.a);
                pixels[i] = coverage == 255 ? (Color32)shaded :
                    (Color32)Color.Lerp(pixels[i], shaded, coverage / 255f);
            }
        }

        private void DrawTileLayer(Color32[] pixels, PixelCell cell, int offsetY)
        {
            if (cell == null || cell.IsCleared) return;
            bool cookie = board.IsCookieCovered(cell);
            bool obstacle = board.IsObstacleCovered(cell);
            bool concealed = !cookie && !obstacle && board.IsConcealed(cell);
            if (pixelProfile != null && cell.Kind == "NormalTopBlockDef" && cell.Group == null &&
                !cookie && !obstacle && !concealed)
            {
                DrawNormalPixel(pixels, offsetY, DisplayColor(cell.ColorId));
                return;
            }
            Color c;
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
            int right = TilePixels - 1;
            int top = TilePixels - 1 + TileFrontHeight;
            bool grouped = !cookie && !obstacle && cell.Group != null;
            bool front = !HasVisibleTile(cell.X, cell.Y + 1);
            bool topEdge = !grouped || !SameBigBlock(cell, cell.X, cell.Y - 1);
            bool roundLeft = !HasVisibleTile(cell.X - 1, cell.Y);
            bool roundRight = !HasVisibleTile(cell.X + 1, cell.Y);
            bool roundBottom = !HasVisibleTile(cell.X, cell.Y + 1);
            bool roundTop = !HasVisibleTile(cell.X, cell.Y - 1);
            bool rightEdge = !grouped || !SameBigBlock(cell, cell.X + 1, cell.Y);
            Color frontColor = Color.Lerp(c, Color.black, .34f);
            for (int py = Mathf.Max(0, offsetY); py <= Mathf.Min(pixels.Length / TilePixels - 1, top + offsetY); py++)
                for (int px = 0; px < TilePixels; px++)
                {
                    int localY = py - offsetY;
                    const float radius = 5f;
                    float sideDist = Mathf.Min(roundLeft ? px : radius, roundRight ? right - px : radius);
                    float endDist = Mathf.Min(roundBottom ? localY : radius, roundTop ? top - localY : radius);
                    float dx = Mathf.Max(0f, radius - sideDist);
                    float dy = Mathf.Max(0f, radius - endDist);
                    float coverage = Mathf.Clamp01(radius + .5f - Mathf.Sqrt(dx * dx + dy * dy));
                    if (coverage <= 0f) continue;

                    Color upper = c;
                    if (cookie || obstacle)
                    {
                        float sheenX = (px - TilePixels * .36f) / (TilePixels * .66f);
                        float sheenY = (localY - (TileFrontHeight + (top - TileFrontHeight) * .68f)) / (TilePixels * .58f);
                        float sheen = Mathf.Clamp01(1f - sheenX * sheenX - sheenY * sheenY);
                        upper = Color.Lerp(c, Color.white, .055f + sheen * sheen * .12f);
                    }
                    Color v = front
                        ? Color.Lerp(frontColor, upper, Mathf.SmoothStep(0f, 1f, (localY - TileFrontHeight + 2f) / 2f))
                        : upper;

                    if (cell.Kind == "WallTopBlockDef") v *= .75f;

                    if (concealed && cell.Group == null)
                    {
                        float u = (px + .5f) / TilePixels - .5f;
                        float vMark = (localY + .5f) / TilePixels - .76f;
                        float arc = Mathf.Abs(new Vector2(u, vMark - .14f).magnitude - .13f) - .038f;
                        if (u < 0f && vMark < .14f) arc = 1f;
                        float stem = new Vector2(u - .03f, vMark - .015f).magnitude - .045f;
                        float dot = new Vector2(u, vMark + .105f).magnitude - .038f;
                        float opacity = Mathf.Clamp01(.5f - Mathf.Min(arc, Mathf.Min(stem, dot)) * TilePixels);
                        v = Color.Lerp(v, Color.white, opacity);
                    }
                    if (cookie)
                    {
                        float u = (px + .5f) / TilePixels;
                        float y = (localY + .5f) / TilePixels;
                        float dot = Mathf.Min(Vector2.Distance(new Vector2(u, y), new Vector2(.30f, .86f)),
                            Vector2.Distance(new Vector2(u, y), new Vector2(.68f, .62f)));
                        v = Color.Lerp(v, FromHex("5F3929"), Mathf.Clamp01(.5f + (.065f - dot) * TilePixels));
                    }

                    if (grouped && (rightEdge && px == right ||
                        front && localY == 0 || topEdge && localY == top))
                        v = Color.Lerp(v, FromHex("DED4FF"), .4f);
                    int index = py * TilePixels + px;
                    pixels[index] = Color.Lerp(pixels[index], v, coverage);
                }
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
            RefreshGold();
            RefreshBoosterStates();
            RefreshSpeedPurchase();
            levelText.text = "LEVEL " + game.LevelNumber;
            UpdateBoardCounters();
            bool hasKeys = game.Board != null && game.Board.InitialKeys > 0;
            trayKeyBadge.gameObject.SetActive(hasKeys);
            if (hasKeys) trayKeyCount.text = game.Board.KeysObtained + "/" + game.Board.InitialKeys;
            ShowQueue();
            ShowTray();
            RefreshFailure();
            RefreshVictory();
        }

        private const float QueueRiseDuration = .16f / FlowGame.BlockMoveSpeedMultiplier;
        private readonly Dictionary<int, float> queueRises = new Dictionary<int, float>();
        private readonly List<int> tickingQueueColumns = new List<int>();

        internal bool IsQueueColumnMoving(int column) => queueRises.ContainsKey(column);

        internal void HoldQueueColumn(int column) => queueRises.Add(column, -1f);

        private void TickQueueRises(float deltaTime)
        {
            tickingQueueColumns.Clear();
            tickingQueueColumns.AddRange(queueRises.Keys);
            bool refresh = false;
            foreach (int column in tickingQueueColumns)
            {
                float elapsed = queueRises[column];
                if (elapsed < 0f) continue;
                elapsed += deltaTime;
                if (elapsed >= QueueRiseDuration)
                {
                    queueRises.Remove(column);
                    refresh = true;
                }
                else queueRises[column] = elapsed;

                float progress = Mathf.Clamp01(elapsed / QueueRiseDuration);
                float rowHeight = queueContainer.rect.height * QueueRowPitch;
                float rise = progress * progress * (3f - 2f * progress);
                float hop = Mathf.Sin(progress * Mathf.PI) * .12f;
                float offset = (rise + hop) * rowHeight;
                for (int row = 0; row < PreviewRows; row++)
                {
                    var rect = (RectTransform)nextImages[column * PreviewRows + row].transform.parent;
                    rect.anchoredPosition = elapsed < QueueRiseDuration ? Vector2.up * offset : Vector2.zero;
                }
            }
            if (refresh) ShowQueue();
        }

        private const int PreviewRows = FlowQueue.VisibleRows - 1;
        private const float BoosterBottom = .005f;
        private const float BoosterHeight = .086f;
        private const float QueueBottom = BoosterBottom + BoosterHeight + .001f;
        private const float QueueHeight = .318f - QueueBottom;
        private const float QueueColumnPitch = 1.27f;
        private const float QueueRowHeight = QueueRowPitch * .97f;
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

        private void AddTileLayers(RectTransform root, bool rim, float frontHeight = .17f)
        {
            var depth = root.gameObject.AddComponent<Shadow>();
            depth.effectColor = new Color(.28f, .17f, .17f, .31f);
            depth.effectDistance = new Vector2(0f, -3f);
            if (rim)
                AddImageBox(root, "Ivory rim", .012f, .025f, .988f, .975f, FromHex("FFF9F1"));
            var side = rim ? AddImageBox(root, "Lower bevel", .039f, .057f, .961f, .954f, Color.white).GetComponent<Image>() : root.GetComponent<Image>();
            var face = AddImageBox(root, "Raised face", .055f, frontHeight, .945f, .95f, Color.white).GetComponent<Image>();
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
            bool canSelect = game.HasFreeTraySlot;
            for (int i = 0; i < n; i++)
            {
                bool moving = IsQueueColumnMoving(i);
                var front = moving ? null : game.Queue.Peek(i);
                UpdateQueueCard(queueImages[i], queueLabels[i], front);
                queueImages[i].GetComponent<Button>().interactable = canSelect;
                frontLocks[i].Root.gameObject.SetActive(front != null && front.IsLocked(game.Board.KeysObtained));
                for (int row = 0; row < PreviewRows; row++)
                {
                    int index = i * PreviewRows + row;
                    var next = game.Queue.Peek(i, moving ? row : row + 1);
                    nextImages[index].raycastTarget = canSelect && game.Targeting == FlowGame.BoosterKind.SweetPick;
                    UpdateQueueCard(nextImages[index], nextLabels[index], next);
                    nextLocks[index].Root.gameObject.SetActive(next != null && next.IsLocked(game.Board.KeysObtained));
                }

            }
        }

        // Projected from the BoxVisual mesh. Keep lighting separate from the level tint.
        private readonly Dictionary<Image, Image> queueLights = new Dictionary<Image, Image>();
        private Sprite queueBox, queueHidden, queueLight;

        private static Sprite LoadFlowSprite(string name)
        {
            var texture = Resources.Load<Texture2D>("Flow/" + name);
            return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
        }

        private Text AddBoxNumber(Transform parent, string name)
        {
            var label = AddText(parent, name, "", 38, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 9;
            label.resizeTextMaxSize = 38;
            Place(label.rectTransform, .13f, .263f, .87f, .875f);
            var outline = label.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(.12f, .05f, .14f, .8f);
            outline.effectDistance = new Vector2(1.4f, -1.6f);
            return label;
        }

        private void RebuildQueue(int columns)
        {
            queueLights.Clear();
            if (queueBox == null)
            {
                queueBox = LoadFlowSprite("QueueBox");
                queueHidden = LoadFlowSprite("QueueHidden");
                queueLight = LoadFlowSprite("QueueLight");
            }
            iceOverlays.Clear();
            swapIcons.Clear();
            DestroyChildren(queueContainer);
            // Keep columns close together even when the screen is wider than the grid.
            queueContainer.GetComponent<AspectRatioFitter>().aspectRatio = columns * QueueColumnPitch * QueueRowPitch;
            queueImages.Clear(); queueLabels.Clear(); nextImages.Clear(); nextLabels.Clear();
            frontLocks.Clear(); nextLocks.Clear();
            for (int i = 0; i < columns; i++)
            {
                float lo = i / (float)columns + .01f / columns;
                float hi = (i + 1) / (float)columns - .01f / columns;
                for (int row = 0; row < PreviewRows; row++)
                {
                    var bottom = AddQueueTile("Preview " + i + "-" + row, lo, hi, row + 1);
                    var bottomText = AddBoxNumber(bottom, "Coming Next");
                    int previewColumn = i;
                    int depth = row + 1;
                    var pick = bottom.gameObject.AddComponent<FlowPressButton>();
                    pick.Timing = FlowPressButton.TapTiming.Gameplay;
                    pick.transition = Selectable.Transition.None;
                    // OnEnable may already have tinted the preview while the screen was non-interactable.
                    // With transitions off, Unity won't clear that tint when the screen becomes active.
                    var preview = bottom.GetComponent<Image>();
                    preview.CrossFadeColor(Color.white, 0f, true, true);
                    pick.onClick.AddListener(() => game.SelectQueuePiece(previewColumn, depth));
                    nextImages.Add(preview);
                    nextLabels.Add(bottomText);
                    nextLocks.Add(CreateLockIcon(bottom));
                }

                var top = AddQueueTile("Front " + i, lo, hi, 0);
                top.gameObject.AddComponent<CanvasGroup>();
                var btn = top.gameObject.AddComponent<FlowPressButton>();
                btn.Timing = FlowPressButton.TapTiming.Gameplay;
                top.GetComponent<Image>().raycastTarget = true;
                btn.targetGraphic = top.GetComponent<Image>();
                btn.transition = Selectable.Transition.ColorTint;
                var colors = btn.colors;
                colors.highlightedColor = Color.white;
                // Screen transitions already fade the CanvasGroup. Never tint just the front row.
                colors.disabledColor = Color.white;
                colors.pressedColor = new Color(.64f,.78f,.83f,1);
                colors.selectedColor = Color.white;
                btn.colors = colors;
                btn.targetGraphic.CrossFadeColor(Color.white, 0f, true, true);
                int captured = i;
                btn.onClick.AddListener(() =>
                {
                    game.Audio.Play(FlowAudio.Cue.Tap);
                    game.SelectQueueColumn(captured);
                });
                var frontText = AddBoxNumber(top, "Queue Block");
                queueImages.Add(top.GetComponent<Image>());
                queueLabels.Add(frontText);
                frontLocks.Add(CreateLockIcon(top));
            }
        }

        private Sprite lockLeft, lockRight;

        private LockIcon CreateLockIcon(Transform parent, bool breaking = false)
        {
            if (lockLeft == null)
            {
                var sheet = Resources.Load<Texture2D>("Flow/BattlePass/Lock");
                float half = sheet.width / 2f;
                Sprite Half(float x) => Sprite.Create(sheet, new Rect(x,0,half,sheet.height),
                    Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
                lockLeft = Half(0);
                lockRight = Half(half);
            }
            var icon = new LockIcon { Root = NewRect("Padlock", parent) };
            icon.Root.anchorMin = icon.Root.anchorMax = breaking ? Vector2.one * .5f : new Vector2(.1f,.86f);
            float height = breaking ? 32 : 23;
            icon.Root.sizeDelta = new Vector2(height * lockLeft.texture.width / lockLeft.texture.height, height);
            icon.Opacity = icon.Root.gameObject.AddComponent<CanvasGroup>();
            icon.Opacity.blocksRaycasts = false;
            var left = AddImage(icon.Root,"Left half",Color.white,false);
            var right = AddImage(icon.Root,"Right half",Color.white,false);
            left.sprite = lockLeft;
            right.sprite = lockRight;
            icon.Left = left.rectTransform;
            icon.Right = right.rectTransform;
            Place(icon.Left, 0, 0, .5f, 1);
            Place(icon.Right, .5f, 0, 1, 1);
            return icon;
        }

        public void AnimateUnlockedBlocks(int previousKeys)
        {
            game.Audio.Play(FlowAudio.Cue.Unlock);
            int keys = game.Board.KeysObtained;
            for (int column = 0; column < game.Queue.Columns; column++)
                for (int depth = 0; depth <= PreviewRows && game.Queue.Peek(column, depth) is QueuePiece piece; depth++)
                {
                    if (!piece.IsLocked(previousKeys) || piece.IsLocked(keys)) continue;
                    // While a column rises, depth zero is still drawn in the first preview slot.
                    int row = depth + (IsQueueColumnMoving(column) ? 1 : 0);
                    if (row > PreviewRows) continue;
                    var source = row == 0 ? frontLocks[column] : nextLocks[column * PreviewRows + row - 1];
                    var effect = CreateLockIcon(slimeLayer, breaking: true);
                    effect.Root.anchoredPosition = OnCanvas(source.Root);
                    breakingLocks.Add(effect);
                }
        }

        private RectTransform AddQueueTile(string name, float left, float right, int row)
        {
            float bottom = 1f - (row + 1) * QueueRowPitch + (QueueRowPitch - QueueRowHeight) * .5f;
            var tile = AddSquareTile(queueContainer, name, left, bottom, right, bottom + QueueRowHeight);
            return DecorateQueueTile(tile);
        }

        private RectTransform DecorateQueueTile(RectTransform tile)
        {
            tile.GetComponent<AspectRatioFitter>().aspectRatio = queueBox.rect.width / queueBox.rect.height;
            var box = tile.GetComponent<Image>();
            box.type = Image.Type.Simple;
            box.sprite = queueBox;
            var shadow = tile.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(.18f,.09f,.16f,.29f);
            shadow.effectDistance = new Vector2(0f,-3f);
            var light = AddImage(tile, "Box lighting", Color.white, false);
            light.sprite = queueLight;
            Stretch(light.rectTransform);
            queueLights.Add(box, light);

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
            var swap = AddImageBox(tile, "Color Swap", .295f, .01f, .705f, .28f, FromHex("FFF8E5"));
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
            bg.gameObject.SetActive(piece != null);
            if (piece == null) return;
            bool hidden = piece.Kind == "HiddenQueueBlockDef";
            bg.sprite = hidden ? queueHidden : queueBox;
            bg.color = hidden ? Color.white : PieceColour(piece);
            queueLights[bg].enabled = !hidden;
            var ice = iceOverlays[bg];
            bool frozen = piece.IsFrozen;
            ice.Layer.gameObject.SetActive(frozen);
            if (frozen) ice.Count.text = piece.FreezeLeft.ToString();
            label.text = frozen || hidden ? "" : piece.UnitsLeft.ToString();
            label.color = Color.white;

            var swap = swapIcons[bg];
            swap.gameObject.SetActive(piece.Kind == "ColorSwapQueueBlockDef");
        }

        private void EnsureTraySlots()
        {
            int capacity = game.TrayCapacity;
            for (int i = trayImages.Count; i < capacity; i++)
            {
                float lo = i / (float)capacity + .004f;
                float hi = (i + 1) / (float)capacity - .004f;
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
            slime.Tile.raycastTarget = false;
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
            slime.ArrivalTarget = slime.Target;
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
            if (!slimes.TryGetValue(piece, out var slime) ||
                slime.Arrival < FlowGame.SlimeArrivalDuration || slime.Shift < TrayShiftDuration) return false;

            Delivery delivery;
            if (availableRunners.Count > 0) delivery = availableRunners.Pop();
            else
            {
                var runner = new FlowSlimeView(slimeLayer, font, "Slime courier", false);
                runner.Root.anchorMin = runner.Root.anchorMax = new Vector2(.5f, .5f);
                var cargo = AddImage(runner.Root, "Carried color block", Color.white);
                Place(cargo.rectTransform, .30f, .30f, .70f, .70f);
                AddTileLayers(cargo.rectTransform, false, .30f);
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
            Color pixelColor = DisplayColor(cell.ColorId);
            delivery.Runner.SetSpecies(game.RandomUnlockedSlime(), pixelColor, true);
            delivery.Runner.SetCarryPose(null);
            delivery.Runner.Root.gameObject.SetActive(true);
            TintTile(delivery.Cargo, pixelColor);
            delivery.Cargo.gameObject.SetActive(false);
            deliveries.Add(delivery);
            return true;
        }

        private Vector2 CellOnCanvas(int x, int y)
        {
            var rect = boardGrid.rect;
            var local = new Vector3(rect.xMin + (x + .5f) / board.Width * rect.width,
                rect.yMax - (y + .5f) / board.Height * rect.height, 0f);
            return slimeLayer.InverseTransformPoint(boardGrid.TransformPoint(local));
        }

        public void TickSlimeAnimations(float deltaTime)
        {

            TickDeliveries(deltaTime);
            TickQueueRises(deltaTime);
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
                    slime.Root.anchoredPosition = Vector2.Lerp(slime.From, slime.ArrivalTarget, ease) + Vector2.up * Mathf.Sin(t * Mathf.PI) * 70;
                    if (t >= 1)
                    {
                        game.Audio.Play(FlowAudio.Cue.Land);
                        int column = slime.Piece.Column;
                        queueRises[column] = 0f;
                        for (int row = PreviewRows - 1; row >= 0; row--)
                            nextImages[column * PreviewRows + row].transform.parent.SetAsLastSibling();
                        if (slime.ArrivalTarget != slime.Target)
                        {
                            slime.ShiftFrom = slime.ArrivalTarget;
                            slime.Shift = 0f;
                        }
                    }
                    if (t >= 1 && slime.HiddenInFlight)
                    {
                        slime.HiddenInFlight = false;
                        RefreshTrayBlock(slime);
                        revealed = true;
                    }
                }
                else if (slime.Shift < TrayShiftDuration)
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
                    float liftTime = distance / PickupRunSpeed;
                    if (!delivery.PickedUp)
                    {
                        delivery.PickedUp = true;
                        courierRoutes = null;
                        game.CompleteCourierPickup(delivery.Cell, delivery.IsRocket);
                        delivery.Cargo.gameObject.SetActive(true);
                        game.Audio.Play(delivery.IsRocket ? FlowAudio.Cue.Rocket : FlowAudio.Cue.Eat);
                    }

                    var cargo = delivery.Cargo.rectTransform;
                    var pixel = CellOnCanvas(delivery.Cell.X, delivery.Cell.Y);
                    var aboveHead = Vector2.up * (delivery.Runner.Root.rect.height * .66f);
                    float t = Mathf.Clamp01(liftTime / PickupLiftDuration);
                    float eased = t * t * (3f - 2f * t);
                    cargo.anchoredPosition = Vector2.Lerp(pixel - position, aboveHead, eased)
                        + Vector2.up * (4f * t * (1f - t) * 5f);
                    cargo.localScale = Vector3.one * (Mathf.Lerp(.72f, 1f, eased) + .15f * Mathf.Sin(t * Mathf.PI));
                    cargo.localRotation = Quaternion.Euler(0f, 0f, -15f * Mathf.Sin(t * Mathf.PI));
                    delivery.Runner.SetCarryPose(cargo.anchoredPosition, cargo.rect.width * cargo.localScale.x);
                    distance = Mathf.Max(0f, liftTime - PickupLiftDuration) * ReturnRunSpeed;
                    bool outside = true;
                    for (int step = path.Count - 2; outside && step >= 0; step--)
                        outside = MoveAlong(ref position, CellOnCanvas(path[step].X, path[step].Y), ref distance);
                    if (outside) position = FollowCaveRoute(entry, distance / ReturnRunSpeed, out hop);
                }

                delivery.Runner.Root.anchoredPosition = position;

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
            ClearSlam();
            ClearCosmic();
            queueRises.Clear();
            foreach (var image in nextImages)
                ((RectTransform)image.transform.parent).anchoredPosition = Vector2.zero;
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
            var box = AddImageBox(toolbar, "Level Number Field", .045f, .075f, .65f, .465f, Color.white);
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

        private void PlayEnteredLevel() => PlayEnteredLevel(levelInput, homeFeedback);

        private void PlayEnteredLevel(InputField input, Text feedback)
        {
            int maxLevel = FlowLevelRepository.MaxLevel;
            if (!int.TryParse(input.text, out int number) || number < 1 || number > maxLevel)
            {
                feedback.text = "Enter a level from 1 to " + maxLevel + ".";
                input.Select();
                input.ActivateInputField();
                return;
            }
            game.Open(number);
        }

        private RectTransform AddToyPanel(Transform parent, string name, float left, float bottom, float right, float top,
            Color surface, Color edge)
        {
            var backing = AddImageBox(parent, name, left, bottom, right, top, edge);
            backing.GetComponent<Image>().sprite = roundButton;
            var shadow = backing.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(.24f, .12f, .18f, .37f);
            shadow.effectDistance = new Vector2(0f, -5f);
            AddImageBox(backing, "Panel surface", .022f, .042f, .978f, .978f, surface);
            return backing;
        }

        private Text AddPlaque(Transform parent, string label, float left, float bottom, float right, float top, Color tone, int size)
        {
            var plaque = AddToyPanel(parent, "Title plaque", left, bottom, right, top, tone, Color.Lerp(tone, titleColor, .51f));
            AddImageBox(plaque, "Plaque sheen", .075f, .82f, .925f, .91f, new Color(1f, 1f, 1f, .19f));
            var text = AddText(plaque, "Plaque title", label, size, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 14;
            text.resizeTextMaxSize = size;
            Place(text.rectTransform, .07f, .12f, .93f, .94f);
            var stroke = text.gameObject.AddComponent<Outline>();
            stroke.effectColor = Color.Lerp(tone, titleColor, .62f);
            stroke.effectDistance = new Vector2(2f, -2f);
            return text;
        }

        private Text AddHomePlayButton(Transform parent)
        {
            var slot = NewRect("Play area", parent);
            Place(slot, .18f, .244f, .82f, .391f);
            var image = AddImage(slot, "Play", Color.white, false);
            var fit = image.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = 2.75f;
            image.sprite = homeSkins[(int)HomeTone.Lime];
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = .5f;
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<FlowPressButton>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = Color.white;
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(.83f, .9f, .77f);
            button.colors = colors;
            button.onClick.AddListener(() =>
            {
                game.Audio.Play(FlowAudio.Cue.Tap);
                game.Restart();
            });
            var label = AddText(image.transform, "Level", "", 49, FontStyle.Bold,
                FromHex("336900"), TextAnchor.MiddleCenter);
            Place(label.rectTransform, .08f, .22f, .92f, .91f);
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 14;
            label.resizeTextMaxSize = 49;
            return label;
        }

        private Text AddButton(Transform parent, string label, float x0, float y0, float x1, float y1, Action pressed, Color? tone = null)
        {
            Color faceColor = tone ?? FromHex("FFD18D");
            var image = AddImage(parent, "Button " + label, Color.Lerp(faceColor, titleColor, .48f));
            Place(image.rectTransform, x0, y0, x1, y1);
            image.raycastTarget = true;
            var depth = image.gameObject.AddComponent<Shadow>();
            depth.effectColor = Color.Lerp(image.color, FromHex("422C31"), .58f);
            depth.effectDistance = new Vector2(0f, -5f);
            var face = AddImage(image.transform, "Molded button face", faceColor, false);
            face.sprite = lacqueredButton;
            face.type = Image.Type.Sliced;
            Color lip = Color.Lerp(faceColor, Color.white, .66f);
            var edge = AddImage(image.transform, "Molded edge lip", lip, false);
            edge.sprite = rounded;
            edge.type = Image.Type.Sliced;
            edge.transform.SetAsFirstSibling();
            Place(edge.rectTransform, .017f, .083f, .983f, .992f);
            Place(face.rectTransform, .033f, .135f, .967f, .978f);
            var button = image.gameObject.AddComponent<FlowPressButton>();
            button.targetGraphic = face;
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
            var text = AddText(image.transform, "Button Text", label, 17, FontStyle.Bold, ReadableOn(faceColor), TextAnchor.MiddleCenter);
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 10;
            text.resizeTextMaxSize = 17;
            Place(text.rectTransform, .045f, .14f, .955f, .95f);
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
            return luminance > .22f ? FromHex("38243A") : Color.white;
        }
        private Texture2D BuildWoodBackground()
        {
            const int width = 240;
            const int height = 128;
            var pixels = new Color32[width * height];
            var bands = new[] { 0, 33, 69, 101, 143, 177, 212, width };
            var light = FromHex("FFE1AB");
            var dark = FromHex("AD653B");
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
                        float edgeShade = Mathf.Abs(x / (float)width - .5f);
                        pixels[y * width + x] = Color.Lerp(shade, dark, seam * .30f + grain * .10f + edgeShade * .20f);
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
        private static Sprite BuildButtonSurface()
        {
            const int size = 96;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var p = new Vector2((x + .5f) / size * 2f - 1f, (y + .5f) / size * 2f - 1f);
                const float radius = .38f;
                var corner = new Vector2(Mathf.Max(0f, Mathf.Abs(p.x) - (1f - radius)),
                    Mathf.Max(0f, Mathf.Abs(p.y) - (1f - radius)));
                float distance = corner.magnitude - radius;

                float top = Mathf.Clamp01(p.y * .5f + .5f);
                float curve = Mathf.SmoothStep(0f, 1f, top);
                float bevel = Mathf.Clamp01(1f + distance * 9f);
                float reflection = Mathf.Clamp01(1f - Mathf.Abs(p.y - .66f + p.x * p.x * .18f) * 5f);
                float brightness = Mathf.Clamp01(.67f + curve * .29f - bevel * (1f - top) * .24f + reflection * .13f);
                Color shade = Color.white * brightness;
                shade.a = Mathf.Clamp01(.5f - distance * size * .5f);
                pixels[y * size + x] = shade;
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f),
                140f, 0, SpriteMeshType.FullRect, new Vector4(21, 0, 21, 0));
        }

        private static Sprite BuildRoundedSprite(int radius = 14)
        {
            const int w = 64;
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
            float border = Mathf.Min(w / 2f - 1, radius + 2);
            return Sprite.Create(tex, new Rect(0, 0, w, w), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, Vector4.one * border);
        }
    }
}
