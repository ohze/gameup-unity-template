using GameUp.Core;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameUp.SDK
{
    public class AdmobNetwork : MonoBehaviour, IAdNetwork, INativeOverlayNetwork
    {
        [Tooltip("Để trống = dùng asset GameUpAdsConfig chung của project (Resources/GameUpSDK/GameUpAdsConfig).")]
        [SerializeField] private GameUpAdsConfig configOverride;

        // --- LEGACY v1: dữ liệu cũ nằm trong prefab, chỉ còn dùng cho migrate ---
        [HideInInspector] [SerializeField] private List<string> testDevices;
        [HideInInspector] [SerializeField] private bool showMediationInspector;
        [HideInInspector] [SerializeField] private AdUnitConfig interstitialConfig;
        [HideInInspector] [SerializeField] private AdUnitConfig rewardedConfig;
        [HideInInspector] [SerializeField] private AdUnitConfig appOpenConfig;
        [HideInInspector] [SerializeField] private AdUnitConfig bannerConfig;
        [HideInInspector] [SerializeField] private AdUnitConfig nativeAdConfig;

#if ADMOB_DEPENDENCIES_INSTALLED
        /// <summary>Google đợi adapter chậm nhất tới 30 giây mới báo init xong; quá mốc này (giây) thì load luôn bằng các mạng đã sẵn sàng.</summary>
        private const float AdapterInitTimeout = 10f;

        private bool _isInitializing;
#endif

        public bool IsInitialized { get; private set; }

        public Action<IAdNetwork> OnInitialized { get; set; }

        public MediationProvider MediationProvider { get; set; } = MediationProvider.Admob;
        public IInterstitialAd InterstitialAd { get; private set; }
        public IRewardedAd RewardedAd { get; private set; }
        public IAppOpenAd AppOpenAd { get; private set; }
        public IBannerAd BannerAd { get; private set; }

        public INativeFullScreenAd NativeFullScreenAd { get; private set; }

        public INativeOverlayAd NativeOverlayAd { get; private set; }

        private void OnDestroy() => NativeOverlayAd?.Dispose();

        public AdmobAdsSettings Settings => GameUpAdsConfig.Resolve(configOverride)?.admob;

        public void Initialize()
        {
#if ADMOB_DEPENDENCIES_INSTALLED
            if (IsInitialized || _isInitializing) return;

            var settings = Settings;
            if (settings == null)
            {
                GULogger.Error("GameUp", "AdmobNetwork: thiếu GameUpAdsConfig, bỏ qua init.");
                return;
            }

            _isInitializing = true;
            var timeInit = Time.realtimeSinceStartup;
            GULogger.Log("GameUp", $"Initializing Admob Network: {Time.realtimeSinceStartup}");

            GoogleMobileAds.Api.MobileAds.SetRequestConfiguration(BuildRequestConfiguration(settings));

            // MobileAds.RaiseAdEventsOnUnityMainThread đã obsolete từ GMA 10.7 (khuyến nghị dùng
            // MobileAdsEventExecutor.ExecuteInUpdate). Mọi callback dưới đây về từ thread native, nên
            // phần nào đụng Unity API / state đều được đẩy về main thread thủ công.
            GoogleMobileAds.Api.MobileAds.Initialize(initStatus =>
            {
                GoogleMobileAds.Common.MobileAdsEventExecutor.ExecuteInUpdate(() =>
                {
                    GULogger.Log("GameUp", $"Initialized Admob Network: {Time.realtimeSinceStartup} - Total time initialized: {Time.realtimeSinceStartup - timeInit}");
                    foreach (var adapter in initStatus.getAdapterStatusMap())
                    {
                        var status = adapter.Value;
                        GULogger.Log($"[AdMob Init] adapter: {adapter.Key} | status: {status.InitializationState} | Độ trễ: {status.Latency}ms | Phản hồi: {status.Description}");
                    }
                    CompleteInitialization(settings);
                });
            });
            TimerHelper.Schedule(AdapterInitTimeout, () => CompleteInitialization(settings));
#endif
        }

#if ADMOB_DEPENDENCIES_INSTALLED
        /// <summary>Chạy một lần: khi mọi adapter init xong, hoặc khi hết <see cref="AdapterInitTimeout"/>.</summary>
        private void CompleteInitialization(AdmobAdsSettings settings)
        {
            if (IsInitialized) return;

            IsInitialized = true;
            GULogger.Log("[GameUp] AdmobNetwork Initialized.");

            var units = GameUpAdsConfig.Resolve(configOverride).GetActiveAdmobUnits(MediationPriority.GetInstalledProviders());
            InterstitialAd = new AdmobInterstitialAd(units.interstitial);
            RewardedAd = new AdmobRewardedAd(units.rewarded);
            BannerAd = new AdmobBannerDispatcher(units.banner);
            AppOpenAd = new AdmobAppOpenAd(units.appOpen);
            NativeFullScreenAd = new AdmobNativeFullscreenAd(units.nativeAd);
            NativeOverlayAd = new AdmobNativeOverlayAd(units.nativeOverlay, settings.nativeOverlayOptions);
            OnInitialized?.Invoke(this);

            // Thứ tự = format cần sớm nhất trước (AOA lúc resume, inter sau màn đầu).
            AdPreloadScheduler.Schedule(settings.preloadStaggerSeconds,
                AppOpenAd.LoadAll,
                InterstitialAd.LoadAll,
                RewardedAd.LoadAll,
                BannerAd.LoadAll,
                NativeFullScreenAd.LoadAll,
                NativeOverlayAd.LoadAll);

            if (!settings.showMediationInspector) return;
            GoogleMobileAds.Api.MobileAds.OpenAdInspector(error =>
            {
                if (error != null)
                    GULogger.Error("GameUp", $"AdmobNetwork OpenAdInspector: {error.GetMessage()}");
            });
        }

        /// <summary>
        /// Ngoài test devices, RequestConfiguration còn mang các cờ tuân thủ: COPPA
        /// (TagForChildDirectedTreatment), GDPR (TagForUnderAgeOfConsent) và mức nội dung tối đa.
        /// Unspecified = không khai báo, giữ nguyên mặc định của AdMob.
        /// </summary>
        private static GoogleMobileAds.Api.RequestConfiguration BuildRequestConfiguration(AdmobAdsSettings settings)
        {
            var config = new GoogleMobileAds.Api.RequestConfiguration
            {
                TestDeviceIds = settings.testDevices
            };

            switch (settings.tagForChildDirectedTreatment)
            {
                case ChildDirectedTreatment.True:
                    config.TagForChildDirectedTreatment = GoogleMobileAds.Api.TagForChildDirectedTreatment.True;
                    break;
                case ChildDirectedTreatment.False:
                    config.TagForChildDirectedTreatment = GoogleMobileAds.Api.TagForChildDirectedTreatment.False;
                    break;
            }

            switch (settings.tagForUnderAgeOfConsent)
            {
                case UnderAgeOfConsent.True:
                    config.TagForUnderAgeOfConsent = GoogleMobileAds.Api.TagForUnderAgeOfConsent.True;
                    break;
                case UnderAgeOfConsent.False:
                    config.TagForUnderAgeOfConsent = GoogleMobileAds.Api.TagForUnderAgeOfConsent.False;
                    break;
            }

            switch (settings.maxAdContentRating)
            {
                case AdContentRating.G: config.MaxAdContentRating = GoogleMobileAds.Api.MaxAdContentRating.G; break;
                case AdContentRating.PG: config.MaxAdContentRating = GoogleMobileAds.Api.MaxAdContentRating.PG; break;
                case AdContentRating.T: config.MaxAdContentRating = GoogleMobileAds.Api.MaxAdContentRating.T; break;
                case AdContentRating.MA: config.MaxAdContentRating = GoogleMobileAds.Api.MaxAdContentRating.MA; break;
            }

            return config;
        }
#endif

        public void SetConsent(bool isConsent) { }

#if UNITY_EDITOR
        /// <summary>Xuất dữ liệu cũ trong prefab ra dạng settings mới (chỉ dùng cho công cụ migrate).</summary>
        public AdmobAdsSettings ExportLegacySettings()
        {
            return new AdmobAdsSettings
            {
                testDevices = testDevices != null ? new List<string>(testDevices) : new List<string>(),
                showMediationInspector = showMediationInspector,
                units = new AdUnitConfigSet
                {
                    banner = bannerConfig?.CloneMigrated() ?? new AdUnitConfig(),
                    interstitial = interstitialConfig?.CloneMigrated() ?? new AdUnitConfig(),
                    rewarded = rewardedConfig?.CloneMigrated() ?? new AdUnitConfig(),
                    appOpen = appOpenConfig?.CloneMigrated() ?? new AdUnitConfig(),
                    nativeAd = nativeAdConfig?.CloneMigrated() ?? new AdUnitConfig()
                }
            };
        }
#endif
    }
}
