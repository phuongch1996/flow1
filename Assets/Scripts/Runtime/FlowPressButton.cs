using UnityEngine;
using UnityEngine.UI;

namespace FLow
{
    public sealed class FlowPressButton : Button
    {
        public RectTransform Visual;
        private FlowPressRegion region;
        private Rect bounds;
        private bool pressed;
        private float amount;
        private Vector3 rest;
        private bool animating;
        private RectTransform Target => Visual != null ? Visual : (RectTransform)transform;

        public void PressRegion(Image artwork, RectTransform hit)
        {
            region = artwork.GetComponent<FlowPressRegion>();
            if (region == null) region = artwork.gameObject.AddComponent<FlowPressRegion>();
            bounds = Rect.MinMaxRect(hit.anchorMin.x, hit.anchorMin.y, hit.anchorMax.x, hit.anchorMax.y);
        }

        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            base.DoStateTransition(state, instant);
            pressed = state == SelectionState.Pressed;
            if (pressed && !animating && isActiveAndEnabled)
            {
                rest = Target.localScale;
                animating = true;
                // Give even a quick tap a visible first frame.
                Apply(.48f);
            }
        }

        private void LateUpdate()
        {
            if (!animating) return;
            Apply(Mathf.MoveTowards(amount, pressed ? 1f : 0f,
                Time.unscaledDeltaTime / (pressed ? .065f : .115f)));
            if (!pressed && amount == 0f) animating = false;
        }

        private void Apply(float value)
        {
            amount = value;
            float ease = value * (2f - value);
            Target.localScale = Vector3.Scale(rest, new Vector3(1f - .035f * ease, 1f - .105f * ease, 1f));
            if (region != null) region.SetPress(this, bounds, ease);
        }

        protected override void OnDisable()
        {
            if (animating) Apply(0f);
            animating = pressed = false;
            base.OnDisable();
        }
    }
}
