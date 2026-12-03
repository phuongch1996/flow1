using UnityEngine;
using UnityEngine.UI;

namespace FLow
{
    // Procedural uGUI character: shares the existing canvas, needs no art package.
    public sealed class FlowSlimeView
    {
        public readonly RectTransform Root;
        public readonly RectTransform Mouth;
        private readonly RectTransform body;
        private readonly RectTransform leftEye;
        private readonly RectTransform rightEye;
        private readonly Image skin;
        private readonly Image leftHand;
        private readonly Image rightHand;
        private readonly Image crest;
        private readonly Image leftOrnament;
        private readonly Image rightOrnament;
        private int variant = -1;
        private readonly Text counter;
        private readonly CanvasGroup opacity;
        private readonly float phase;
        private static Sprite blob;
        private static Sprite circle;
        public float Eating;
        public float Chewing;

        public FlowSlimeView(Transform parent, Font font, string name, bool showCount)
        {
            if (blob == null) blob = BuildShape(false);
            if (circle == null) circle = BuildShape(true);
            Root = Rect(name, parent, 0, 0, 1, 1);
            opacity = Root.gameObject.AddComponent<CanvasGroup>();
            opacity.blocksRaycasts = false;
            opacity.interactable = false;
            phase = Random.value * 6.28f;
            Part(Root, "Shadow", circle, new Color(0, 0, 0, .22f), .06f, .02f, .94f, .18f);
            body = Rect("Squishy body", Root, .01f, .12f, .99f, 1);
            Part(body, "Outline", blob, new Color(.08f, .13f, .19f), 0, 0, 1, 1);
            skin = Part(body, "Jelly", blob, Color.white, .035f, .035f, .965f, .97f);
            crest = Part(body, "Crest", circle, Color.white, 0, 0, 1, 1);
            leftOrnament = Part(body, "Left ornament", circle, Color.white, 0, 0, 1, 1);
            rightOrnament = Part(body, "Right ornament", circle, Color.white, 0, 0, 1, 1);
            Part(body, "Gloss", circle, new Color(1, 1, 1, .38f), .18f, .67f, .42f, .85f);
            Part(body, "Gloss dot", circle, new Color(1, 1, 1, .65f), .46f, .77f, .54f, .86f);
            leftEye = Part(body, "Left eye", circle, Color.white, .23f, .34f, .39f, .60f).rectTransform;
            rightEye = Part(body, "Right eye", circle, Color.white, .61f, .34f, .77f, .60f).rectTransform;
            Part(leftEye, "Pupil", circle, new Color(.07f, .12f, .18f), .28f, .08f, .87f, .79f);
            Part(rightEye, "Pupil", circle, new Color(.07f, .12f, .18f), .13f, .08f, .72f, .79f);
            Part(leftEye, "Eye shine", circle, Color.white, .32f, .54f, .52f, .75f);
            Part(rightEye, "Eye shine", circle, Color.white, .2f, .54f, .4f, .75f);
            Part(body, "Left blush", circle, new Color(1, .52f, .64f, .6f), .10f, .26f, .29f, .35f);
            Part(body, "Right blush", circle, new Color(1, .52f, .64f, .6f), .71f, .26f, .90f, .35f);
            Mouth = Part(body, "Mouth", circle, new Color(.23f, .07f, .16f), .42f, .24f, .58f, .33f).rectTransform;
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

        public void SetColor(Color colour)
        {
            skin.color = colour;
            leftHand.color = rightHand.color = Color.Lerp(colour, Color.black, .16f);
            Color.RGBToHSV(colour, out float hue, out float saturation, out float value);
            int nextVariant;
            if (saturation < .18f) nextVariant = 8;
            else if (value < .56f && hue < .17f) nextVariant = 9;
            else nextVariant = Mathf.FloorToInt(hue * 8f + .5f) % 8;
            if (variant == nextVariant) return;
            variant = nextVariant;

            switch (variant)
            {
                case 0: // Red: twin horns.
                    Detail(crest, false, Color.white, 0, 0, 0, 0);
                    Detail(leftOrnament, true, new Color(.52f, .13f, .20f), .10f, .73f, .32f, 1.03f, 32);
                    Detail(rightOrnament, true, new Color(.52f, .13f, .20f), .68f, .73f, .90f, 1.03f, -32);
                    break;
                case 1: // Orange: sunspots.
                    Detail(crest, true, new Color(1f, .37f, .13f), .44f, .72f, .66f, .92f, 20);
                    Detail(leftOrnament, true, new Color(1f, .69f, .26f), .19f, .60f, .30f, .72f);
                    Detail(rightOrnament, true, new Color(1f, .45f, .15f), .69f, .72f, .80f, .84f);
                    break;
                case 2: // Lime: sprout.
                case 3: // Green: tall sprout.
                    Detail(crest, true, new Color(.23f, .49f, .13f), .46f, .78f, .54f, 1f);
                    Detail(leftOrnament, true, new Color(.38f, .78f, .16f), .24f, .90f, .51f, 1.07f, -25);
                    Detail(rightOrnament, true, new Color(.14f, .62f, .27f), .49f, .92f, .77f, variant == 2 ? 1.10f : 1.19f, 28);
                    break;
                case 4: // Cyan: curled ears.
                    Detail(crest, false, Color.white, 0, 0, 0, 0);
                    Detail(leftOrnament, true, new Color(.85f, 1f, .94f), -.04f, .65f, .23f, .91f, -34);
                    Detail(rightOrnament, true, new Color(.85f, 1f, .94f), .77f, .65f, 1.04f, .91f, 34);
                    break;
                case 5: // Blue: snow cap.
                    Detail(crest, true, new Color(.92f, .98f, 1f), .20f, .70f, .80f, .96f);
                    Detail(leftOrnament, true, new Color(.67f, .91f, 1f), .17f, .61f, .39f, .81f, 20);
                    Detail(rightOrnament, true, new Color(.76f, .94f, 1f), .62f, .62f, .83f, .84f, -20);
                    break;
                case 6: // Violet: antenna.
                    Detail(crest, true, new Color(.82f, .65f, 1f), .44f, .98f, .62f, 1.15f);
                    Detail(leftOrnament, true, new Color(.53f, .32f, .83f), .47f, .77f, .56f, 1.04f, -12);
                    Detail(rightOrnament, false, Color.white, 0, 0, 0, 0);
                    crest.transform.SetAsLastSibling();
                    break;
                case 7: // Pink: bow.
                    Detail(crest, true, new Color(1f, .81f, .89f), .48f, .79f, .62f, .94f);
                    Detail(leftOrnament, true, new Color(.87f, .25f, .55f), .29f, .76f, .53f, .95f, -30);
                    Detail(rightOrnament, true, new Color(.97f, .36f, .66f), .57f, .76f, .81f, .95f, 30);
                    break;
                case 8: // Neutral: pearl crest.
                    Detail(crest, true, new Color(.95f, .95f, 1f), .39f, .80f, .61f, 1.06f);
                    Detail(leftOrnament, true, new Color(.73f, .81f, .88f), .25f, .70f, .39f, .83f);
                    Detail(rightOrnament, true, new Color(.73f, .81f, .88f), .61f, .70f, .75f, .83f);
                    break;
                case 9: // Brown: chocolate ears.
                    Detail(crest, true, new Color(.77f, .48f, .31f), .37f, .72f, .63f, .88f);
                    Detail(leftOrnament, true, new Color(.35f, .16f, .10f), .09f, .74f, .32f, 1.03f, 30);
                    Detail(rightOrnament, true, new Color(.35f, .16f, .10f), .68f, .74f, .91f, 1.03f, -30);
                    break;
            }
        }

        private static void Detail(Image image, bool visible, Color color,
            float left, float bottom, float right, float top, float angle = 0f)
        {
            image.gameObject.SetActive(visible);
            if (!visible) return;
            image.color = color;
            image.rectTransform.anchorMin = new Vector2(left, bottom);
            image.rectTransform.anchorMax = new Vector2(right, top);
            image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        internal void SetCarryPose(Vector2? cargoPosition, float cargoWidth = 0f)
        {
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
            body.localScale = new Vector3(1 + idle * .035f + chew * .14f,
                1 - idle * .045f - chew * .12f, 1);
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

        private static Sprite BuildShape(bool ellipse)
        {
            const int size = 96;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + .5f) / size * 2 - 1;
                    float ny = (y + .5f) / size;
                    float distance = ellipse
                        ? nx * nx + (ny * 2 - 1) * (ny * 2 - 1)
                        : nx * nx / .92f + (ny - .46f) * (ny - .46f) / .235f;
                    float alpha = Mathf.Clamp01((1 - distance) * 48);
                    if (!ellipse)
                    {
                        float floor = .09f + .035f * Mathf.Cos(nx * 13);
                        alpha *= Mathf.Clamp01((ny - floor) * 96);
                    }
                    float light = ellipse ? 1 : .80f + ny * .20f;
                    pixels[y * size + x] = new Color(light, light, light, alpha);
                }
            tex.SetPixels32(pixels);
            tex.Apply();
            tex.filterMode = FilterMode.Bilinear;
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100);
        }
    }
}
