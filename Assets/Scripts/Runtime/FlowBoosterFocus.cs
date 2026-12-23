using UnityEngine;
using UnityEngine.UI;

namespace FLow
{
    public sealed partial class FlowUI
    {
        private RectTransform focusLayer, focusCancel;
        private readonly RectTransform[] curtains = new RectTransform[4];
        private Text focusHint;
        private Image focusIcon;

        private void RefreshFocus()
        {
            if (!game.Targeting.HasValue)
            {
                if (focusLayer != null) focusLayer.gameObject.SetActive(false);
                return;
            }
            if (focusLayer == null)
            {
                focusLayer = NewRect("Booster focus", gameScreen);
                Stretch(focusLayer);
                for (int i = 0; i < curtains.Length; i++)
                {
                    var dim = AddImage(focusLayer, "Shade", new Color(0,0,0,.76f), false);
                    dim.raycastTarget = true;
                    curtains[i] = dim.rectTransform;
                }
                focusHint = AddText(focusLayer, "Target hint", "", 26, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
                focusHint.resizeTextForBestFit = true;
                focusHint.resizeTextMinSize = 10;
                focusHint.resizeTextMaxSize = 26;
                var row = NewRect("Selected row", focusLayer);
                var slot = NewRect("Selected slot", row);
                var face = BoosterArt(slot, "Boosters/Frame", 0,0,1,1);
                focusCancel = face.rectTransform;
                var fit = focusCancel.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                fit.aspectRatio = 1;
                focusCancel.localScale = Vector3.one * 1.08f;
                focusIcon = AddImage(focusCancel,"Selected booster",Color.white,false);
                focusIcon.preserveAspect = true;
                Place(focusIcon.rectTransform,.09f,.11f,.91f,.93f);
                face.raycastTarget = true;
                var cancel = face.gameObject.AddComponent<FlowPressButton>();
                cancel.Timing = FlowPressButton.TapTiming.Gameplay;
                cancel.targetGraphic = face;
                cancel.onClick.AddListener(game.CancelTarget);
            }
            focusLayer.gameObject.SetActive(true);
            focusLayer.SetAsLastSibling();
            var kind = game.Targeting.Value;
            var badge = boosterStates.Find(b => b.Kind == kind);
            focusIcon.sprite = badge.Icon;
            var source = (RectTransform)badge.Tile.parent;
            var rowBounds = (RectTransform)source.parent;
            var target = (RectTransform)focusCancel.parent;
            target.anchorMin = source.anchorMin;
            target.anchorMax = source.anchorMax;
            target.offsetMin = target.offsetMax = Vector2.zero;
            var rowCopy = (RectTransform)target.parent;
            rowCopy.anchorMin = rowBounds.anchorMin;
            rowCopy.anchorMax = rowBounds.anchorMax;
            rowCopy.offsetMin = rowCopy.offsetMax = Vector2.zero;
            focusHint.text = kind switch
            {
                FlowGame.BoosterKind.SweetPick => "Tap a block in any row",
                FlowGame.BoosterKind.Blaster => "Tap a pixel to smash a 4 × 4 area",
                _ => "Tap a color to collect all matching pixels"
            };
            bool pick = kind == FlowGame.BoosterKind.SweetPick;
            Place(focusHint.rectTransform,.04f,pick ? .34f : .31f,.96f,pick ? .405f : .375f);
            LayoutFocus();
        }

        internal void LayoutFocus()
        {
            var area = game.Targeting == FlowGame.BoosterKind.SweetPick ? (RectTransform)queueContainer.parent : boardSlot;
            var bounds = focusLayer.rect;
            if (bounds.width <= 0 || bounds.height <= 0) return;
            Vector2 Anchor(Vector2 corner) => Rect.PointToNormalized(bounds,
                focusLayer.InverseTransformPoint(area.TransformPoint(corner)));
            var lo = Anchor(area.rect.min);
            var hi = Anchor(area.rect.max);
            Place(curtains[0],-1,-1,2,lo.y);
            Place(curtains[1],-1,hi.y,2,2);
            Place(curtains[2],-1,lo.y,lo.x,hi.y);
            Place(curtains[3],hi.x,lo.y,2,hi.y);
        }
    }
}
