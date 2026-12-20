using System;
using UnityEngine;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using GoogleMobileAds.Ump.Api;

namespace FLow
{
    // Google sample placements only. Production builds need FLow's own app and reward unit IDs.
    public sealed class FlowVideoAds : MonoBehaviour
    {
#if UNITY_IOS
        const string Unit = "ca-app-pub-3940256099942544/1712485313";
#else
        const string Unit = "ca-app-pub-3940256099942544/5224354917";
#endif
        RewardedAd ready;
        bool initialized, loading, showing;
        float retryAt, expires;

        static void Main(Action action) => MobileAdsEventExecutor.ExecuteInUpdate(action);

        void Start()
        {
            MobileAdsEventExecutor.Initialize();
            ConsentInformation.Update(new ConsentRequestParameters(), error => Main(() =>
            {
                if (!this) return;
                if (error != null) Begin();
                else ConsentForm.LoadAndShowConsentFormIfRequired(_ => Main(Begin));
            }));
        }

        void Begin()
        {
            if (!this || !ConsentInformation.CanRequestAds()) return;
            MobileAds.Initialize(_ => Main(() => { if (this) initialized = true; }));
        }

        internal bool NeedsPrivacy => ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;
        internal void Privacy()
        {
            Clear();
            ConsentForm.ShowPrivacyOptionsForm(_ => Main(() => { if (this && !initialized) Begin(); }));
        }

        void Clear()
        {
            ready?.Destroy();
            ready = null;
        }
        void OnDestroy() => Clear();

        void Update()
        {
            if (!initialized || showing || loading || Time.unscaledTime < retryAt) return;
            if (ready != null && Time.unscaledTime < expires && ready.CanShowAd()) return;
            Clear();
            if (!ConsentInformation.CanRequestAds()) return;
            loading = true;
            RewardedAd.Load(Unit, new AdRequest(), (ad, error) => Main(() =>
            {
                if (!this) { ad?.Destroy(); return; }
                loading = false;
                if (error != null || ad == null || !ConsentInformation.CanRequestAds())
                {
                    ad?.Destroy();
                    retryAt = Time.unscaledTime + 30f;
                    return;
                }
                ready = ad;
                expires = Time.unscaledTime + 3300f;
            }));
        }

        internal bool CanShow => !showing && ready != null && ready.CanShowAd() && ConsentInformation.CanRequestAds();

        internal void Show(Action<bool> finish)
        {
            if (!CanShow) { finish(false); return; }
            var ad = ready;
            ready = null;
            showing = true;
            bool earned = false, done = false;
            void End(bool success)
            {
                if (done) return;
                done = true;
                showing = false;
                ad.Destroy();
                if (this) finish(success);
            }
            ad.OnAdFullScreenContentClosed += () => Main(() => End(earned));
            ad.OnAdFullScreenContentFailed += _ => Main(() => End(false));
            try { ad.Show(_ => Main(() => earned = true)); }
            catch { End(false); throw; }
        }
    }
}
