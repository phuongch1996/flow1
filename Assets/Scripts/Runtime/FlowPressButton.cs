using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FLow
{
    public sealed class FlowPressButton : Button
    {
        private const float DownTime = .05f;
        private const float ReturnTime = .08f;
        public RectTransform Visual;
        private Vector2 rest;
        private Vector2 lastPosition;
        private float travel;
        private float elapsed;
        private bool animating;
        private bool clickPending;
        private RectTransform Target => Visual != null ? Visual : (RectTransform)transform;

        public override void OnPointerDown(PointerEventData eventData)
        {
            base.OnPointerDown(eventData);
            if (eventData.button == PointerEventData.InputButton.Left && IsInteractable())
                StartBounce();
        }

        public override void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || !IsInteractable()) return;
            if (animating) clickPending = true;
            else base.OnPointerClick(eventData);
        }

        public override void OnSubmit(BaseEventData eventData)
        {
            if (!IsActive() || !IsInteractable()) return;
            StartBounce();
            clickPending = true;
        }

        private void StartBounce()
        {
            if (animating) return;
            rest = lastPosition = Target.anchoredPosition;
            travel = Mathf.Clamp(Target.rect.height * .025f, 1.5f, 3f);
            elapsed = 0f;
            animating = true;
        }

        private void LateUpdate()
        {
            if (!animating) return;
            elapsed += Mathf.Min(Time.unscaledDeltaTime, DownTime);
            float fraction = elapsed < DownTime ? elapsed / DownTime :
                1f - Mathf.Clamp01((elapsed - DownTime) / ReturnTime);
            Apply(Mathf.SmoothStep(0f, 1f, fraction));
            if (elapsed < DownTime + ReturnTime) return;
            animating = false;
            bool invoke = clickPending && IsInteractable();
            clickPending = false;
            if (invoke) onClick.Invoke();
        }

        private void Apply(float amount)
        {
            var target = Target;
            if (target.anchoredPosition != lastPosition) rest = target.anchoredPosition;
            lastPosition = rest + Vector2.down * (travel * amount);
            target.anchoredPosition = lastPosition;
        }

        protected override void OnDisable()
        {
            if (animating) Apply(0f);
            animating = clickPending = false;
            base.OnDisable();
        }
    }
}
