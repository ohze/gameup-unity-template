using System;
using GameUp.Core;
using UnityEngine;

namespace GameUp.SDK
{
    public class MaxNetwork : MonoBehaviour, IAdNetwork
    {
        [Tooltip("Để trống = dùng asset GameUpAdsConfig chung của project (Resources/GameUpSDK/GameUpAdsConfig).")]
        [SerializeField] private GameUpAdsConfig configOverride;

        // --- LEGACY v1: dữ liệu cũ nằm trong prefab, chỉ còn dùng cho migrate ---
        [HideInInspector] [SerializeField] private string sdkKey;
        [HideInInspector] [SerializeField] private bool showMediationDebugger;
        [HideInInspector] [SerializeField] private AdUnitConfig rewardedConfig;
        [HideInInspector] [SerializeField] private AdUnitConfig interstitialConfig;
        [HideInInspector] [SerializeField] private AdUnitConfig bannerConfig;
        [HideInInspector] [SerializeField] private AdUnitConfig appOpenAdConfig;
        [HideInInspector] [SerializeField] private AdUnitConfig nativeAdConfig;

        public Action<IAdNetwork> OnInitialized { get; set; }
        public MediationProvider MediationProvider { get; set; } = MediationProvider.Max;
        public bool IsInitialized { get; private set; }

        // Expose Providers
        public IRewardedAd RewardedAd { get; private set; }
        public IInterstitialAd InterstitialAd { get; private set; }
        public IBannerAd BannerAd { get; private set; }
        public IAppOpenAd AppOpenAd { get; private set; }

        public INativeFullScreenAd NativeFullScreenAd { get; private set; }

        public MaxAdsSettings Settings => GameUpAdsConfig.Resolve(configOverride)?.max;

#if MAXSDK_DEPENDENCIES_INSTALLED
        private bool _isInitializing;
        private MaxBannerAd _maxBanner;
        private MaxAdFormat[] _maxFullscreens;
#endif

        public void Initialize()
        {
#if MAXSDK_DEPENDENCIES_INSTALLED
            // InitializeAll có thể chạy lại (RetryInitializeAfterConsent) trong lúc MAX còn đang init: đăng ký handler
            // lần hai sẽ tạo hai bộ format và nhân đôi sự kiện revenue.
            if (IsInitialized || _isInitializing) return;

            var settings = Settings;
            if (settings == null)
            {
                GULogger.Error("GameUp", "MaxNetwork: thiếu GameUpAdsConfig, bỏ qua init.");
                return;
            }

            _isInitializing = true;

            // Mặc định MAX bắn event fullscreen trên background thread khi app bị ad che, trong khi handler đụng
            // Unity API và state không thread-safe. Phải đặt trước khi init.
            MaxSdkBase.InvokeEventsOnUnityMainThread = true;

            MaxSdk.SetVerboseLogging(settings.verboseLogging);
            ApplyTestDevices(settings);
            ApplySdkKey(settings);

            MaxSdkCallbacks.OnSdkInitializedEvent += HandleSdkInitialized;
            MaxSdk.InitializeSdk();
#endif
        }

        private void OnDestroy()
        {
#if MAXSDK_DEPENDENCIES_INSTALLED
            // Event của MAX là static: không gỡ thì instance đã Destroy vẫn nhận callback (rõ nhất khi tắt Domain Reload).
            MaxSdkCallbacks.OnSdkInitializedEvent -= HandleSdkInitialized;
            _maxBanner?.Dispose();
            if (_maxFullscreens == null) return;
            foreach (var format in _maxFullscreens) format.Dispose();
#endif
        }

#if MAXSDK_DEPENDENCIES_INSTALLED
        private void HandleSdkInitialized(MaxSdkBase.SdkConfiguration configuration)
        {
            if (IsInitialized) return;

            _isInitializing = false;
            IsInitialized = true;

            if (!configuration.IsSuccessfullyInitialized)
                GULogger.Error("GameUp", "MaxNetwork: MAX init không thành công — kiểm tra SDK Key và kết nối mạng.");
            // SDK key trống hoặc sai vẫn được native báo là init thành công, chỉ thiếu country (server chưa trả cấu hình).
            else if (string.IsNullOrEmpty(configuration.CountryCode))
                GULogger.Error("GameUp", "MaxNetwork: MAX chưa nhận được cấu hình từ server nên sẽ không có quảng cáo — kiểm tra SDK Key (86 ký tự) và kết nối mạng.");
            else
                GULogger.Log("GameUp", $"MaxNetwork Initialized | country={configuration.CountryCode} | testMode={configuration.IsTestModeEnabled}");

            var settings = Settings;
            var units = settings.units;
            var appOpen = new MaxAppOpenAd(units.appOpen);
            var interstitial = new MaxInterstitialAd(units.interstitial);
            var rewarded = new MaxRewardedAd(units.rewarded);
            _maxBanner = new MaxBannerAd(units.banner, settings.bannerBackgroundColor);
            _maxFullscreens = new MaxAdFormat[] { appOpen, interstitial, rewarded };

            AppOpenAd = appOpen;
            InterstitialAd = interstitial;
            RewardedAd = rewarded;
            BannerAd = _maxBanner;
            NativeFullScreenAd = new DummyNativeFullscreenAd();

            // Trước khi load: AdsManager phải gắn xong handler thì mới không lỡ callback của ad về sớm.
            OnInitialized?.Invoke(this);

            // Thứ tự = format cần sớm nhất trước (App Open cho cold start, inter sau màn đầu) — đúng khuyến nghị của MAX.
            AdPreloadScheduler.Schedule(settings.preloadStaggerSeconds,
                AppOpenAd.LoadAll,
                InterstitialAd.LoadAll,
                RewardedAd.LoadAll,
                BannerAd.LoadAll);

            if (settings.showMediationDebugger) MaxSdk.ShowMediationDebugger();
        }

        private static void ApplyTestDevices(MaxAdsSettings settings)
        {
            var ids = settings.testDevices?.FindAll(id => !string.IsNullOrWhiteSpace(id));
            if (ids == null || ids.Count == 0) return;
            MaxSdk.SetTestDeviceAdvertisingIdentifiers(ids.ToArray());
        }

        /// <summary>
        /// SetSdkKey đã deprecated (MAX khuyến nghị để key trong AppLovinSettings — Editor tự chép sang đó khi Save và trước
        /// khi build) nhưng vẫn còn ở bản MAX mới nhất. Vẫn gọi để key trong GameUpAdsConfig luôn thắng, kể cả khi gắn
        /// configOverride hoặc build bằng pipeline bỏ qua bước đồng bộ.
        /// </summary>
        private static void ApplySdkKey(MaxAdsSettings settings)
        {
            if (string.IsNullOrWhiteSpace(settings.sdkKey))
            {
                GULogger.Warning("GameUp", "MaxNetwork: GameUpAdsConfig chưa có MAX SDK Key — dùng key trong AppLovin Integration Manager nếu có.");
                return;
            }
#pragma warning disable 0618
            MaxSdk.SetSdkKey(settings.sdkKey.Trim());
#pragma warning restore 0618
        }
#endif

        /// <summary>
        /// Có UMP (AdMob trong project) thì KHÔNG gọi SetHasUserConsent: MAX và các adapter tự đọc chuỗi TCF do UMP ghi.
        /// Cờ nhị phân này chỉ dành cho app không có CMP, mà giá trị truyền vào lại gộp cả ATT — đặt nó sẽ báo
        /// "đã đồng ý" cho user EEA từ chối cá nhân hoá, và báo "từ chối GDPR" cho user chỉ từ chối ATT.
        ///
        /// Cũng không suy SetDoNotSell từ consent GDPR: đó là tín hiệu opt-out của luật bang tại Mỹ, chỉ set khi app
        /// có UI opt-out riêng — gắn bừa làm tụt eCPM của user Mỹ mà không có lý do pháp lý nào.
        /// </summary>
        public void SetConsent(bool isConsent)
        {
#if MAXSDK_DEPENDENCIES_INSTALLED && !ADMOB_DEPENDENCIES_INSTALLED
            MaxSdk.SetHasUserConsent(isConsent);
#endif
        }

#if UNITY_EDITOR
        /// <summary>Xuất dữ liệu cũ trong prefab ra dạng settings mới (chỉ dùng cho công cụ migrate).</summary>
        public MaxAdsSettings ExportLegacySettings()
        {
            return new MaxAdsSettings
            {
                sdkKey = sdkKey,
                showMediationDebugger = showMediationDebugger,
                units = new AdUnitConfigSet
                {
                    banner = bannerConfig?.CloneMigrated() ?? new AdUnitConfig(),
                    interstitial = interstitialConfig?.CloneMigrated() ?? new AdUnitConfig(),
                    rewarded = rewardedConfig?.CloneMigrated() ?? new AdUnitConfig(),
                    // v1: setup window ghi nhầm vào "appOpenConfig" trong khi field thật là "appOpenAdConfig".
                    appOpen = appOpenAdConfig?.CloneMigrated() ?? new AdUnitConfig(),
                    nativeAd = nativeAdConfig?.CloneMigrated() ?? new AdUnitConfig()
                }
            };
        }
#endif
    }
}
