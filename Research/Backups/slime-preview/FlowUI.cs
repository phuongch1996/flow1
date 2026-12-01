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
        private readonly Text levelText;
        private readonly Text detailsText;
        private readonly Text progressText;
        private readonly Text statusText;
        private readonly Text variantText;
        private readonly Text trayLabel;
        private readonly Image progressFill;
        private readonly RectTransform queueContainer;
        private readonly RectTransform trayContainer;
        private readonly RawImage boardImage;
        private readonly RectTransform successOverlay;
        private readonly List<Image> queueImages = new List<Image>();
        private readonly List<Text> queueLabels = new List<Text>();
        private readonly List<Image> nextImages = new List<Image>();
        private readonly List<Text> nextLabels = new List<Text>();
        private readonly List<Image> trayImages = new List<Image>();
        private readonly List<Text> trayTexts = new List<Text>();
        private Texture2D boardTexture;
        private FlowBoard board;
        private const int TilePixels = 6;
        private readonly Color background = FromHex("505050");
        private readonly Color panel = FromHex("172538");
        private readonly Color card = FromHex("233954");
        private readonly Color titleColor = FromHex("F0F8FF");
        private readonly Color secondary = FromHex("B3C7DA");
        private readonly Color accent = FromHex("3CDDB5");

        public FlowUI(FlowGame owner)
        {
            game = owner;
            font = GetFont();
            rounded = BuildRoundedSprite();
            var canvasGO = new GameObject("FLow UI - generated at runtime", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGO.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = canvasGO.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(720, 1280);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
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

            var bg = AddImage(root, "Night Blue Background", background, false);
            Stretch(bg.rectTransform);
            var bgUpper = AddImage(root, "Upper Accent", FromHex("142B43"), false);
            Place(bgUpper.rectTransform, 0, 0.58f, 1, 1);

            // Header: level name, performance/progress values, and navigation.
            AddImageBox(root, "Header", 0.025f, 0.928f, 0.975f, 0.99f, panel);
            levelText = AddText(root, "Level", "LEVEL 001", 36, FontStyle.Bold, titleColor, TextAnchor.MiddleLeft);
            Place(levelText.rectTransform, 0.07f, 0.938f, 0.56f, 0.985f);
            detailsText = AddText(root, "Difficulty", "", 16, FontStyle.Normal, secondary, TextAnchor.MiddleRight);
            Place(detailsText.rectTransform, 0.49f, 0.945f, 0.94f, 0.979f);

            var toolbar = AddImageBox(root, "Toolbar", .025f, .865f, .975f, .922f, panel);
            AddButton(toolbar, "PREV", 0.015f, .12f, .19f, .88f, () => game.PreviousLevel());
            AddButton(toolbar, "RESTART", .215f, .12f, .435f, .88f, () => game.Restart());
            variantText = AddButton(toolbar, "A / B / C", .46f, .12f, .71f, .88f, () => game.NextVariant());
            AddButton(toolbar, "NEXT", .735f, .12f, .985f, .88f, () => game.NextLevel());

            var boardPanel = AddImageBox(root, "Pixel Art Board", .025f, .422f, .975f, .856f, FromHex("505050"));
            var boardBacking = AddImage(boardPanel, "Board Inner", FromHex("505050"));
            Place(boardBacking.rectTransform, .028f, .035f, .972f, .969f);
            boardImage = new GameObject("Generated Pixel Art", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter)).GetComponent<RawImage>();
            boardImage.transform.SetParent(boardBacking.transform, false);
            Place(boardImage.rectTransform, .035f, .03f, .965f, .97f);
            var ratio = boardImage.GetComponent<AspectRatioFitter>();
            ratio.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            ratio.aspectRatio = 1;
            boardImage.color = Color.white;
            boardImage.raycastTarget = false;

            var progressPanel = AddImageBox(root, "Progress", .055f, .405f, .945f, .427f, card);
            progressFill = AddImage(progressPanel, "Progress Fill", accent);
            progressFill.type = Image.Type.Filled;
            progressFill.fillMethod = Image.FillMethod.Horizontal;
            progressFill.fillOrigin = 0;
            progressFill.fillAmount = 0f;
            Stretch(progressFill.rectTransform);
            progressText = AddText(root, "Progress Percentage", "0%", 15, FontStyle.Bold, titleColor, TextAnchor.MiddleCenter);
            Place(progressText.rectTransform, .08f, .401f, .92f, .433f);

            var queuePanel = AddImageBox(root, "Queue", .025f, .24f, .975f, .395f, panel);
            var queueLabel = AddText(queuePanel, "Queue Label", "QUEUE  -  TAP FRONT BLOCK", 19, FontStyle.Bold, secondary, TextAnchor.MiddleLeft);
            Place(queueLabel.rectTransform, .038f, .86f, .95f, .99f);
            queueContainer = NewRect("Queue Columns", queuePanel);
            Place(queueContainer, .02f, .03f, .98f, .83f);

            var trayPanel = AddImageBox(root, "Tray", .025f, .143f, .975f, .228f, panel);
            trayLabel = AddText(trayPanel, "Tray Label", "TRAY 0 / 5", 16, FontStyle.Bold, secondary, TextAnchor.MiddleLeft);
            Place(trayLabel.rectTransform, .04f, .77f, .95f, .98f);
            trayContainer = NewRect("Tray Slots", trayPanel);
            Place(trayContainer, .02f, .04f, .98f, .75f);

            var boosts = AddImageBox(root, "Prototype Boosters", .025f, .067f, .975f, .137f, panel);
            AddButton(boosts, "+ MORE SLOT", .018f, .12f, .318f, .9f, () => game.MoreSlot(), FromHex("237E86"));
            AddButton(boosts, "SWEET PICK", .35f, .12f, .655f, .9f, () => game.SweetPick(), FromHex("7C4DAB"));
            AddButton(boosts, "UFO", .685f, .12f, .982f, .9f, () => game.UFO(), FromHex("B67535"));
            statusText = AddText(root, "Gameplay Status", "", 17, FontStyle.Normal, secondary, TextAnchor.MiddleCenter);
            Place(statusText.rectTransform, .045f, .01f, .955f, .062f);

            successOverlay = NewRect("Level Complete Overlay", root);
            Stretch(successOverlay);
            AddImage(successOverlay, "Dim", new Color(0.02f, 0.06f, 0.11f, .91f));
            Stretch((RectTransform)successOverlay.GetChild(0));
            var successPanel = AddImageBox(successOverlay, "Win Popup", .13f, .35f, .87f, .66f, FromHex("213C52"));
            var winTitle = AddText(successPanel, "Win Text", "LEVEL CLEAR!", 38, FontStyle.Bold, accent, TextAnchor.MiddleCenter);
            Place(winTitle.rectTransform, .06f, .65f, .94f, .9f);
            var winSub = AddText(successPanel, "Win Description", "Pixel art complete.\nThis is a reconstructed gameplay prototype.", 19, FontStyle.Normal, titleColor, TextAnchor.MiddleCenter);
            Place(winSub.rectTransform, .065f, .3f, .935f, .68f);
            AddButton(successPanel, "NEXT LEVEL", .21f, .06f, .79f, .27f, () => game.NextLevel(), FromHex("158E78"));
            successOverlay.gameObject.SetActive(false);
            EnsureTraySlots();
        }

        public void ShowBoard(FlowBoard newBoard)
        {
            board = newBoard;
            if (boardTexture != null) UnityEngine.Object.Destroy(boardTexture);
            if (newBoard == null) { boardImage.texture = null; return; }
            boardTexture = new Texture2D(board.Width * TilePixels, board.Height * TilePixels, TextureFormat.RGBA32, false);
            boardTexture.filterMode = FilterMode.Point;
            boardTexture.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < board.Height; y++)
                for (int x = 0; x < board.Width; x++) DrawTile(board.CellAt(x, y), x, y);
            boardTexture.Apply(false, false);
            boardImage.texture = boardTexture;
            boardImage.GetComponent<AspectRatioFitter>().aspectRatio = board.Width / (float)board.Height;
        }

        public void PaintCell(PixelCell cell)
        {
            if (boardTexture == null || cell == null) return;
            DrawTile(cell, cell.X, cell.Y);
            DrawTile(board.CellAt(cell.X - 1, cell.Y), cell.X - 1, cell.Y);
            DrawTile(board.CellAt(cell.X + 1, cell.Y), cell.X + 1, cell.Y);
            DrawTile(board.CellAt(cell.X, cell.Y - 1), cell.X, cell.Y - 1);
            DrawTile(board.CellAt(cell.X, cell.Y + 1), cell.X, cell.Y + 1);
        }

        public void FlushBoard() { if (boardTexture != null) boardTexture.Apply(false, false); }

        private void DrawTile(PixelCell cell, int x, int y)
        {
            if (board == null || boardTexture == null || x < 0 || y < 0 || x >= board.Width || y >= board.Height) return;
            var p = new Color32[TilePixels * TilePixels];
            Color c = background;
            bool drawn = cell != null && !cell.IsCleared;
            if (drawn)
            {
                if (cell.Kind == "WallTopBlockDef") c = FromHex("3C4857");
                else if (cell.Kind == "HiddenTopBlockDef" && !board.IsExposed(cell)) c = FromHex("334052");
                else
                {
                    c = board.Palette[Mathf.Clamp(cell.ColorId, 0, board.Palette.Length - 1)];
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
                        if (py == TilePixels - 1 || px == 0) v *= 1.065f;
                        if (py == 0 || px == TilePixels - 1) v *= .86f;
                        if (cell.Kind == "WallTopBlockDef") v *= .75f;
                    }
                    p[py * TilePixels + px] = v;
                }
            boardTexture.SetPixels32(x * TilePixels, (board.Height - y - 1) * TilePixels, TilePixels, TilePixels, p);
        }

        public void UpdateAll()
        {
            levelText.text = "LEVEL " + game.LevelNumber.ToString("000");
            detailsText.text = "D" + game.Difficulty + "  |  " + game.Variant + "  |  " + game.InitialTileCount + " PIXELS";
            variantText.text = "SET " + game.Variant;
            float pct = game.InitialTileCount <= 0 ? 0f : 1f - game.Board.Remaining / (float)game.InitialTileCount;
            pct = Mathf.Clamp01(pct);
            progressFill.fillAmount = pct;
            progressText.text = Mathf.RoundToInt(pct * 100) + "%  |  " + (game.Board == null ? 0 : game.Board.Remaining) + " LEFT";
            statusText.text = game.Message;
            trayLabel.text = "TRAY  " + game.Tray.Count + " / " + game.TrayCapacity +
                (game.Board == null ? "" : "    KEYS " + game.Board.KeysObtained);
            ShowQueue();
            ShowTray();
            successOverlay.gameObject.SetActive(game.IsCompleted && game.IsSuccess);
        }

        private void ShowQueue()
        {
            int n = game.Queue == null ? 0 : game.Queue.Columns;
            if (queueImages.Count != n) RebuildQueue(n);
            for (int i = 0; i < n; i++)
            {
                UpdateQueueCard(queueImages[i], queueLabels[i], game.Queue.Peek(i), true);
                UpdateQueueCard(nextImages[i], nextLabels[i], game.Queue.Peek(i, 1), false);
            }
        }

        private void RebuildQueue(int columns)
        {
            DestroyChildren(queueContainer);
            queueImages.Clear(); queueLabels.Clear(); nextImages.Clear(); nextLabels.Clear();
            for (int i = 0; i < columns; i++)
            {
                float lo = i / (float)columns + .01f / columns;
                float hi = (i + 1) / (float)columns - .01f / columns;
                var bottom = AddImageBox(queueContainer, "Next " + i, lo, .01f, hi, .33f, card);
                var bottomText = AddText(bottom, "Coming Next", "", 16, FontStyle.Bold, secondary, TextAnchor.MiddleCenter);
                Stretch(bottomText.rectTransform);
                nextImages.Add(bottom.GetComponent<Image>());
                nextLabels.Add(bottomText);

                var top = AddImageBox(queueContainer, "Front " + i, lo, .37f, hi, .99f, card);
                var btn = top.gameObject.AddComponent<Button>();
                top.GetComponent<Image>().raycastTarget = true;
                btn.targetGraphic = top.GetComponent<Image>();
                btn.transition = Selectable.Transition.ColorTint;
                var colors = btn.colors;
                colors.highlightedColor = Color.white;
                colors.pressedColor = new Color(.64f,.78f,.83f,1);
                colors.selectedColor = Color.white;
                btn.colors = colors;
                int captured = i;
                btn.onClick.AddListener(() => game.SelectQueueColumn(captured));
                var frontText = AddText(top, "Queue Block", "", 20, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
                Place(frontText.rectTransform, .03f, .02f, .97f, .98f);
                queueImages.Add(top.GetComponent<Image>());
                queueLabels.Add(frontText);
            }
        }

        private void UpdateQueueCard(Image bg, Text label, QueuePiece p, bool active)
        {
            if (p == null)
            {
                bg.color = FromHex("263245");
                label.text = "-";
                label.color = secondary;
                return;
            }
            Color c = game.Board != null ? game.Board.Palette[Mathf.Clamp(p.ColorId, 0, game.Board.Palette.Length - 1)] : card;
            if (!active) c = Color.Lerp(c, background, .55f);
            if (p.Kind == "HiddenQueueBlockDef" && !active) c = card;
            bg.color = c;
            string head = p.Kind == "HiddenQueueBlockDef" && !active ? "???" : "C" + p.ColorId;
            label.text = active ? head + "  x" + p.UnitsLeft + "\n" + p.ShortKind : head + "  x" + p.UnitsLeft;
            if (active && p.FreezeLeft > 0) label.text += "\nICE " + p.FreezeLeft;
            if (active && p.Kind == "LockQueueBlockDef") label.text += "\nK " + p.KeysRequired;
            if (active && !p.IsToggleOpen) label.text += "\nCLOSED";
            label.color = ReadableOn(c);
        }

        private void EnsureTraySlots()
        {
            if (trayImages.Count == 8) return;
            DestroyChildren(trayContainer);
            trayImages.Clear(); trayTexts.Clear();
            for (int i = 0; i < 8; i++)
            {
                float lo = i / 8f + .004f;
                float hi = (i + 1) / 8f - .004f;
                var slot = AddImageBox(trayContainer, "Tray " + i, lo, .04f, hi, .96f, card);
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
                var p = i < game.Tray.Count ? game.Tray[i] : null;
                if (p == null)
                {
                    image.color = card;
                    text.text = "+";
                    text.color = secondary;
                }
                else
                {
                    var c = game.Board.Palette[Mathf.Clamp(p.ColorId, 0, game.Board.Palette.Length - 1)];
                    image.color = c;
                    text.color = ReadableOn(c);
                    text.text = "C" + p.ColorId + "\n" + p.UnitsLeft;
                }
            }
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

        private Text AddButton(Transform parent, string label, float x0, float y0, float x1, float y1, Action pressed, Color? tone = null)
        {
            var image = AddImage(parent, "Button " + label, tone ?? card);
            Place(image.rectTransform, x0, y0, x1, y1);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => pressed?.Invoke());
            var text = AddText(image.transform, "Button Text", label, 17, FontStyle.Bold, titleColor, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform);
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
            float perceived = bg.r * .299f + bg.g * .587f + bg.b * .114f;
            return perceived > .57f ? FromHex("172337") : Color.white;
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
