using System;
using UnityEngine;
using UnityEngine.UI;

namespace FLow
{
    public sealed partial class FlowUI
    {
        private const float SlamContact = .44f;
        private RectTransform slamLayer;
        private Image giant, footprint, shock;
        private readonly Image[] shards = new Image[16];
        private readonly Vector2[] shardStarts = new Vector2[16];
        private int shardCount;
        private float slamTime, giantSize;
        private Vector2 landing;
        private Action slamHit;
        internal bool IsSlamming => slamLayer != null && slamLayer.gameObject.activeSelf;

        private void BuildSlam()
        {
            var blocker = AddImage(gameScreen, "Slime Smash landing", Color.clear, false);
            blocker.raycastTarget = true;
            slamLayer = blocker.rectTransform;
            Stretch(slamLayer);
            footprint = AddImage(slamLayer,"Landing zone",Color.white);
            footprint.type = Image.Type.Sliced;
            footprint.fillCenter = false;
            footprint.pixelsPerUnitMultiplier = 4;
            shock = AddImage(slamLayer,"Shock wave",Color.white);
            shock.sprite = roundButton;
            shock.fillCenter = false;
            shock.pixelsPerUnitMultiplier = 5;
            giant = BoosterArt(slamLayer,"BattlePass/Blaster",.5f,.5f,.5f,.5f);
            giant.rectTransform.pivot = new Vector2(.5f,.055f);
            for (int i = 0; i < shards.Length; i++)
            {
                var chip = shards[i] = AddImage(slamLayer,"Pixel fragment",Color.white);
                chip.pixelsPerUnitMultiplier = 6;
                chip.gameObject.SetActive(false);
            }
            giant.rectTransform.SetAsLastSibling();
        }

        internal void BeginSlam(int left,int top,int right,int bottom,Action impact)
        {
            if (slamLayer == null) BuildSlam();
            slamLayer.gameObject.SetActive(true);
            slamLayer.SetAsLastSibling();
            var first = CellOnCanvas(left,top);
            var last = CellOnCanvas(right-1,bottom-1);
            landing = (first + last) * .5f;
            var area = new Vector2(boardGrid.rect.width * (right-left) / board.Width,
                boardGrid.rect.height * (bottom-top) / board.Height);
            footprint.rectTransform.anchoredPosition = shock.rectTransform.anchoredPosition = landing;
            footprint.rectTransform.sizeDelta = area + Vector2.one * 5;
            giantSize = Mathf.Clamp(area.x * 1.75f, 126f, 228f);
            giant.rectTransform.sizeDelta = Vector2.one * giantSize;
            slamTime = 0;
            slamHit = impact;
            TickSlam(0);
        }

        internal void ScatterPixel(int x,int y,int colorId)
        {
            var chip = shards[shardCount];
            shardStarts[shardCount++] = CellOnCanvas(x,y);
            chip.color = DisplayColor(colorId);
            chip.rectTransform.sizeDelta = Vector2.one * Mathf.Clamp(boardGrid.rect.width / board.Width,9,23);
            chip.gameObject.SetActive(true);
        }

        internal void TickSlam(float delta)
        {
            slamTime += delta;
            float age = slamTime - SlamContact;
            var body = giant.rectTransform;
            footprint.enabled = age < 0;
            shock.enabled = age >= 0 && age < .29f;
            if (age < 0)
            {
                float t = slamTime / SlamContact;
                footprint.color = Color.Lerp(new Color(1,.68f,.06f), Color.white, t);
                body.anchoredPosition = landing + Vector2.up * ((slamLayer.rect.yMax - landing.y + 30) * (1-t*t));
                body.localScale = new Vector3(1-.13f*t,1+.18f*t,1);
                body.localRotation = Quaternion.Euler(0,0,12*(1-t));
                return;
            }
            // Resolve once, even if a slow frame crosses both contact and rebound.
            var hit = slamHit;
            slamHit = null;
            hit?.Invoke();
            float bounce = Mathf.Clamp01((age-.08f)/.26f);
            float lift = 4*bounce*(1-bounce);
            float squash = Mathf.Sin(Mathf.PI*Mathf.Clamp01(age/.16f));
            float fade = 1-Mathf.SmoothStep(0,1,(age-.32f)/.17f);
            body.anchoredPosition = landing + Vector2.up * (giantSize * (.32f*lift + .14f*(1-fade)));
            body.localRotation = Quaternion.identity;
            body.localScale = new Vector3(1+.22f*squash-.1f*lift,1-.30f*squash+.12f*lift,1)*fade;
            float ring = Mathf.Clamp01(age/.29f);
            shock.rectTransform.sizeDelta = Vector2.one * giantSize * (.45f+1.35f*ring);
            shock.color = new Color(1,.88f,.42f,1-ring);
            for (int i=0;i<shardCount;i++)
            {
                var chip = shards[i].rectTransform;
                float angle = i*2.4f;
                var dir = (shardStarts[i]-landing).normalized + new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*.45f;
                var velocity = dir*(giantSize*2.1f) + Vector2.up*(180+45*(i%4));
                chip.anchoredPosition = shardStarts[i] + velocity*age - Vector2.up*(970*age*age);
                chip.localRotation = Quaternion.Euler(0,0,(i%2==0?1:-1)*age*540);
                chip.localScale = Vector3.one*(1-Mathf.SmoothStep(0,1,(age-.17f)/.32f));
            }
            if (age < .5f) return;
            ClearSlam();
            UpdateAll();
        }

        private void ClearSlam()
        {
            slamHit = null;
            for (int i=0;i<shardCount;i++) shards[i].gameObject.SetActive(false);
            shardCount = 0;
            if (slamLayer != null) slamLayer.gameObject.SetActive(false);
        }
    }
}
