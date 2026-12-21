#if MAXSDK_DEPENDENCIES_INSTALLED
namespace GameUp.SDK
{
    public class MaxAppOpenAd : MaxAdFormat, IAppOpenAd
    {
        public MaxAppOpenAd(AdUnitConfig config) : base(config, AdUnitType.AppOpen)
        {
            MaxSdkCallbacks.AppOpen.OnAdLoadedEvent += HandleLoaded;
            MaxSdkCallbacks.AppOpen.OnAdLoadFailedEvent += HandleLoadFailed;
            MaxSdkCallbacks.AppOpen.OnAdHiddenEvent += HandleHidden;
            MaxSdkCallbacks.AppOpen.OnAdDisplayFailedEvent += HandleDisplayFailed;
            MaxSdkCallbacks.AppOpen.OnAdRevenuePaidEvent += HandleRevenuePaid;
        }

        public override void Dispose()
        {
            MaxSdkCallbacks.AppOpen.OnAdLoadedEvent -= HandleLoaded;
            MaxSdkCallbacks.AppOpen.OnAdLoadFailedEvent -= HandleLoadFailed;
            MaxSdkCallbacks.AppOpen.OnAdHiddenEvent -= HandleHidden;
            MaxSdkCallbacks.AppOpen.OnAdDisplayFailedEvent -= HandleDisplayFailed;
            MaxSdkCallbacks.AppOpen.OnAdRevenuePaidEvent -= HandleRevenuePaid;
        }

        protected override bool IsUnitReady(string unitId) => MaxSdk.IsAppOpenAdReady(unitId);
        protected override void LoadUnit(string unitId) => MaxSdk.LoadAppOpenAd(unitId);
        protected override void ShowUnit(string unitId, string where) => MaxSdk.ShowAppOpenAd(unitId, where);

        private void HandleRevenuePaid(string unitId, MaxSdkBase.AdInfo info) =>
            TrackMaxRevenue(unitId, info, "AppOpen");
    }
}
#endif
