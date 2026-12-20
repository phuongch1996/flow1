using UnityEngine;
using UnityEngine.UI;

namespace FLow
{
    // Shared illustrated body with articulated face and hands.
    public sealed class FlowSlimeView
    {
        public readonly RectTransform Root;
        public readonly RectTransform Mouth;
        private readonly RectTransform body;
        private readonly RectTransform leftEye;
        private readonly RectTransform rightEye;
        private readonly Image skin;
        private readonly AspectRatioFitter artFit;
        private readonly Image leftHand;
        private readonly Image rightHand;
        private static Sprite[] skins;
        private static Sprite[] gameplaySkins;
        // Visible silhouette widths in the original botanical sheet, in species order.
        private static readonly int[] courierVisibleWidths = { 317, 305, 281, 331, 293, 315, 325, 357, 339, 327 };
        private static Sprite basicSkin;
        private readonly Text counter;
        private readonly CanvasGroup opacity;
        private readonly float phase;
        private static Sprite circle;
        internal static Sprite CircleSprite => circle == null ? (circle = BuildCircle()) : circle;
        public float Eating;
        public float Chewing;

        public FlowSlimeView(Transform parent, Font font, string name, bool showCount, bool collectionPreview = false,
            bool drawShadow = true)
        {
            if (skins == null) skins = LoadSkins("Flow/BotanicalSlimes");
            if (circle == null) circle = BuildCircle();
            Root = Rect(name, parent, 0, 0, 1, 1);
            opacity = Root.gameObject.AddComponent<CanvasGroup>();
            opacity.blocksRaycasts = false;
            opacity.interactable = false;
            phase = Random.value * 6.28f;
            if (drawShadow && collectionPreview)
                Part(Root, "Shadow", circle, new Color(0, 0, 0, .09f), .29f, .085f, .71f, .15f);
            else if (drawShadow)
                Part(Root, "Shadow", circle, new Color(0, 0, 0, .22f), .06f, .02f, .94f, .18f);
            body = Rect("Squishy body", Root, .01f, .12f, .99f, 1);
            var art = Rect("Artwork", body, 0, 0, 1, 1);
            artFit = art.gameObject.AddComponent<AspectRatioFitter>();
            artFit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            skin = Part(art, "Botanical jelly", skins[0], Color.white, 0, 0, 1, 1);
            leftEye = Part(art, "Left eye", circle, new Color(.13f,.08f,.23f), .32f, .24f, .40f, .36f).rectTransform;
            rightEye = Part(art, "Right eye", circle, new Color(.13f,.08f,.23f), .60f, .24f, .68f, .36f).rectTransform;
            Part(leftEye, "Eye shine", circle, Color.white, .32f, .54f, .52f, .75f);
            Part(rightEye, "Eye shine", circle, Color.white, .2f, .54f, .4f, .75f);
            Part(art, "Left blush", circle, new Color(1, .52f, .64f, .6f), .21f, .22f, .32f, .27f);
            Part(art, "Right blush", circle, new Color(1, .52f, .64f, .6f), .68f, .22f, .79f, .27f);
            Mouth = Part(art, "Mouth", circle, new Color(.23f, .07f, .16f), .45f, .17f, .55f, .23f).rectTransform;
            Part(Mouth, "Pink tongue", circle, new Color(1, .47f, .61f), .15f, .04f, .85f, .40f);
            leftHand = Part(Root, "Left hand", circle, Color.white, .42f, .44f, .58f, .58f);
            rightHand = Part(Root, "Right hand", circle, Color.white, .42f, .44f, .58f, .58f);
            SetCarryPose(null);
            if (showCount)
            {
                var badge = Part(Root, "Counter badge", circle, new Color(.06f, .12f, .20f, .94f), .04f, -.05f, .96f, .28f);
                counter = new GameObject("Units", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
                counter.transform.SetParent(badge.transform, false);
                counter.rectTransform.anchorMin = Vector2.zero;
                counter.rectTransform.anchorMax = Vector2.one;
                counter.rectTransform.offsetMin = counter.rectTransform.offsetMax = Vector2.zero;
                counter.font = font;
                counter.fontSize = 14;
                counter.resizeTextForBestFit = true;
                counter.resizeTextMinSize = 8;
                counter.resizeTextMaxSize = 14;
                counter.fontStyle = FontStyle.Bold;
                counter.alignment = TextAnchor.MiddleCenter;
                counter.color = Color.white;
                counter.raycastTarget = false;
            }
        }

        private static Sprite[] LoadSkins(string resource)
        {
            var texture = Resources.Load<Texture2D>(resource);
            var sprites = new Sprite[10];
            float width = texture.width / 5f, height = texture.height / 2f;
            for (int i = 0; i < sprites.Length; i++)
            {
                var cell = new Rect(i % 5 * width, (1 - i / 5) * height, width, height);
                sprites[i] = Sprite.Create(texture, cell, new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect);
            }
            return sprites;
        }

        internal void SetSpecies(int species, Color colour, bool gameplay)
        {
            if (species == 0)
            {
                if (basicSkin == null)
                {
                    var texture = Resources.Load<Texture2D>("Flow/BasicSlime");
                    basicSkin = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                        new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect);
                }
                skin.sprite = basicSkin;
            }
            else if (gameplay)
            {
                if (gameplaySkins == null) gameplaySkins = LoadSkins("Flow/BotanicalSlimeShading");
                skin.sprite = gameplaySkins[species - 1];
            }
            else skin.sprite = skins[species - 1];

            artFit.aspectRatio = skin.sprite.rect.width / skin.sprite.rect.height;
            // Both sprite sets fit by height in a square courier slot. Match the visible
            // width of Basic (1153 pixels in a 1199-high frame), including atlas padding.
            float scale = gameplay && species > 0
                ? (1153f / 1199f) * (793f / 2f) / courierVisibleWidths[species - 1]
                : 1f;
            artFit.transform.localScale = new Vector3(scale, scale, 1f);
            skin.color = gameplay || species == 0 ? colour :
                Color.Lerp(Color.white, colour, species == 9 ? .90f : .16f);
            leftHand.color = rightHand.color = gameplay ? colour : Color.Lerp(colour, Color.black, .16f);
        }

        internal void SetCarryPose(Vector2? cargoPosition, float cargoWidth = 0f)
        {
            leftHand.enabled = rightHand.enabled = cargoPosition.HasValue;
            var size = Root.rect.size;
            var center = cargoPosition ?? Vector2.down * (size.y * .08f);
            float reach = cargoPosition.HasValue ? cargoWidth * .5f : size.x * .36f;
            leftHand.rectTransform.anchoredPosition = center + Vector2.left * reach;
            rightHand.rectTransform.anchoredPosition = center + Vector2.right * reach;
        }

        public void SetCount(int colorId, int units, bool rocket = false)
        {
            if (counter != null) counter.text = rocket ? units + " SHOTS" : "C" + colorId + " ×" + units;
        }
        public void HideCount()
        {
            if (counter != null) counter.text = "?";
        }
        public void SetOpacity(float alpha) { opacity.alpha = alpha; }

        public void Tick(float time)
        {
            float idle = Mathf.Sin(time * 3.4f + phase);
            float chew = Mathf.Sin(Chewing * 22f) * Mathf.Clamp01(Chewing * 4f);
            body.localScale = new Vector3(1 + chew * .14f, 1 - chew * .12f, 1);
            body.anchoredPosition = new Vector2(0, Mathf.Max(0, idle) * 3);
            float blink = Mathf.Repeat(time + phase, 4.3f) < .12f ? .13f : 1;
            leftEye.localScale = rightEye.localScale = new Vector3(1, blink, 1);
            Mouth.localScale = new Vector3(1 + Eating * .8f, 1 + Eating * 2.2f, 1);
        }

        public void Destroy() { if (Root != null) Object.Destroy(Root.gameObject); }

        private static RectTransform Rect(string name, Transform parent, float x0, float y0, float x1, float y1)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(x0, y0);
            rect.anchorMax = new Vector2(x1, y1);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static Image Part(Transform parent, string name, Sprite sprite, Color colour,
            float x0, float y0, float x1, float y1)
        {
            var rect = Rect(name, parent, x0, y0, x1, y1);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = colour;
            image.raycastTarget = false;
            return image;
        }

        private static Sprite BuildCircle()
        {
            const int size = 96;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + .5f) / size * 2 - 1;
                    float ny = (y + .5f) / size;
                    float distance = nx * nx + (ny * 2 - 1) * (ny * 2 - 1);
                    pixels[y * size + x] = new Color(1, 1, 1, Mathf.Clamp01((1 - distance) * 48));
                }
            tex.SetPixels32(pixels);
            tex.Apply();
            tex.filterMode = FilterMode.Bilinear;
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100);
        }
    }
}
