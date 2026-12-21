#if MAXSDK_DEPENDENCIES_INSTALLED
namespace GameUp.SDK
{
    public class MaxInterstitialAd : MaxAdFormat, IInterstitialAd
    {
        public MaxInterstitialAd(AdUnitConfig config) : base(config, AdUnitType.Interstitial)
        {
            MaxSdkCallbacks.Interstitial.OnAdLoadedEvent += HandleLoaded;
            MaxSdkCallbacks.Interstitial.OnAdLoadFailedEvent += HandleLoadFailed;
            MaxSdkCallbacks.Interstitial.OnAdHiddenEvent += HandleHidden;
            MaxSdkCallbacks.Interstitial.OnAdDisplayFailedEvent += HandleDisplayFailed;
            MaxSdkCallbacks.Interstitial.OnAdRevenuePaidEvent += HandleRevenuePaid;
        }

        public override void Dispose()
        {
            MaxSdkCallbacks.Interstitial.OnAdLoadedEvent -= HandleLoaded;
            MaxSdkCallbacks.Interstitial.OnAdLoadFailedEvent -= HandleLoadFailed;
            MaxSdkCallbacks.Interstitial.OnAdHiddenEvent -= HandleHidden;
            MaxSdkCallbacks.Interstitial.OnAdDisplayFailedEvent -= HandleDisplayFailed;
            MaxSdkCallbacks.Interstitial.OnAdRevenuePaidEvent -= HandleRevenuePaid;
        }

        protected override bool IsUnitReady(string unitId) => MaxSdk.IsInterstitialReady(unitId);
        protected override void LoadUnit(string unitId) => MaxSdk.LoadInterstitial(unitId);
        protected override void ShowUnit(string unitId, string where) => MaxSdk.ShowInterstitial(unitId, where);

        private void HandleRevenuePaid(string unitId, MaxSdkBase.AdInfo info) =>
            TrackMaxRevenue(unitId, info, $"Interstitial_{FloorOf(unitId)}");
    }
}
#endif
