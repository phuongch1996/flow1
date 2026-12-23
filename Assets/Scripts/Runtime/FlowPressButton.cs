using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FLow
{
    public sealed class FlowPressButton : Button
    {
        private const float PressTime = .065f;
        private const float ReleaseTime = .15f;
        private const float HomePopupDelay = .10f;
        private const float TapDepth = .45f;
        private const float Travel = 3f;

        public RectTransform Visual;
        internal enum TapTiming { Menu, HomeIcon, Gameplay }
        internal TapTiming Timing;
        // Only one menu action may be waiting to open or close a panel.
        private static FlowPressButton pendingTap;
        private float clickAt;
        private enum Motion { Idle, Held, Submit, Releasing }
        private Motion motion;
        private int? pointerId;
        private float pressedAt, releasedAt, releaseDepth;
        private RectTransform target;
        private Vector2 restPosition, lastPosition;
        private Vector3 restScale, lastScale;
        private Graphic hit;
        private Vector4 restPadding;

        public override void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || motion == Motion.Held || pendingTap != null ||
                !IsActive() || !IsInteractable()) return;
            base.OnPointerDown(eventData);
            pointerId = eventData.pointerId;
            Begin(Motion.Held);
        }

        public override void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || pointerId != eventData.pointerId) return;
            base.OnPointerUp(eventData);
            // A ScrollRect also sends pointer-up on drag. Only a click can queue an action.
            if (motion == Motion.Held) Release(Time.unscaledTime);
        }

        public override void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || pointerId != eventData.pointerId ||
                motion != Motion.Releasing) return;
            pointerId = null;
            if (pendingTap != null || !IsActive() || !IsInteractable()) return;

            // Even a down/up in one frame should show a press before the panel disappears.
            // Gameplay input still takes effect on release.
            float now = Time.unscaledTime;
            clickAt = Timing == TapTiming.HomeIcon ? now + HomePopupDelay : pressedAt + PressTime;
            if (Timing == TapTiming.Gameplay || now >= clickAt)
            {
                base.OnPointerClick(eventData);
                return;
            }
            pendingTap = this;
            releasedAt = Mathf.Max(now, pressedAt + PressTime);
            releaseDepth = 1f;
        }

        public override void OnSubmit(BaseEventData eventData)
        {
            if (pendingTap != null || !IsActive() || !IsInteractable()) return;
            if (motion != Motion.Held) Begin(Motion.Submit);
            base.OnSubmit(eventData);
        }

        private void Begin(Motion next)
        {
            ResetMotion();
            motion = next;
            pressedAt = Time.unscaledTime;
            target = Visual != null ? Visual : (RectTransform)transform;
            restPosition = lastPosition = target.anchoredPosition;
            restScale = lastScale = target.localScale;
            hit = transform.IsChildOf(target) ? GetComponent<Graphic>() : null;
            if (hit != null) restPadding = hit.raycastPadding;
            Apply(TapDepth);
        }

        private void Release(float now)
        {
            motion = Motion.Releasing;
            releasedAt = now;
            releaseDepth = Mathf.Clamp((now - pressedAt) / PressTime, TapDepth, 1f);
            Apply(releaseDepth);
        }

        private void LateUpdate()
        {
            if (motion == Motion.Idle) return;
            float now = Time.unscaledTime;
            if ((motion == Motion.Held || pendingTap == this) && !IsInteractable())
            {
                ResetMotion();
                return;
            }
            if (motion == Motion.Submit && now >= pressedAt + PressTime)
                Release(pressedAt + PressTime);
            if (motion != Motion.Releasing || now < releasedAt)
            {
                Apply(Mathf.Max(TapDepth, Mathf.SmoothStep(0f, 1f, (now - pressedAt) / PressTime)));
                return;
            }
            bool invoke = pendingTap == this && now >= clickAt;
            if (invoke) pendingTap = null;
            float t = (now - releasedAt) / ReleaseTime;
            if (t >= 1f) ResetMotion();
            else Apply(releaseDepth * (1f - t) * (1f - t) * Mathf.Cos(t * 4.5f));
            if (invoke) onClick.Invoke();
        }

        private void Apply(float depth)
        {
            if (target == null) return;
            // Layout, idle pulses and booster selection can update the pose during a press.
            if (!target.anchoredPosition.Equals(lastPosition)) restPosition = target.anchoredPosition;
            if (!target.localScale.Equals(lastScale)) restScale = target.localScale;
            var scale = new Vector2(1f - .05f * depth, 1f - .09f * depth);
            var shrink = Vector2.one - scale;
            var centerOffset = Vector2.Scale(target.rect.center, shrink);
            float drop = Travel * depth;
            target.localScale = new Vector3(restScale.x * scale.x, restScale.y * scale.y, restScale.z);
            target.anchoredPosition = restPosition + Vector2.Scale(restScale, centerOffset) + Vector2.down * drop;
            lastPosition = target.anchoredPosition;
            lastScale = target.localScale;

            // When the hit graphic moves with the art, preserve its original edges.
            if (hit == null) return;
            var inset = Vector2.Scale(target.rect.size, shrink) * .5f;
            float dy = restScale.y != 0f ? drop / restScale.y : 0f;
            hit.raycastPadding = new Vector4((restPadding.x - inset.x) / scale.x,
                (restPadding.y - inset.y + dy) / scale.y, (restPadding.z - inset.x) / scale.x,
                (restPadding.w - inset.y - dy) / scale.y);
        }

        private void ResetMotion()
        {
            if (pendingTap == this) pendingTap = null;
            if (motion == Motion.Idle) return;
            Apply(0f);
            motion = Motion.Idle;
        }

        protected override void InstantClearState()
        {
            // Selectable clears its pointer on disable and on application focus loss.
            ResetMotion();
            base.InstantClearState();
        }
    }
}
