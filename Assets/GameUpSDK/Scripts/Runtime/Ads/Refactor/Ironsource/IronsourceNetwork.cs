using GameUp.Core;
using System;
using UnityEngine;

namespace GameUp.SDK
{
    public class IronSourceNetwork : MonoBehaviour, IAdNetwork
    {
        [Tooltip("Để trống = dùng asset GameUpAdsConfig chung của project (Resources/GameUpSDK/GameUpAdsConfig).")]
        [SerializeField] private GameUpAdsConfig configOverride;

        // --- LEGACY v1: dữ liệu cũ nằm trong prefab, chỉ còn dùng cho migrate ---
        [HideInInspector] [SerializeField] private string levelPlayAppKey;
        [HideInInspector] [SerializeField] private AdUnitConfig interstitialConfig;
        [HideInInspector] [SerializeField] private AdUnitConfig rewardedConfig;
        [HideInInspector] [SerializeField] private AdUnitConfig bannerConfig;

        public Action<IAdNetwork> OnInitialized { get; set; }
        public MediationProvider MediationProvider { get; set; } = MediationProvider.IronSource;
        public bool IsInitialized { get; private set; }
        public IInterstitialAd InterstitialAd { get; private set; }
        public IRewardedAd RewardedAd { get; private set; }
        public IAppOpenAd AppOpenAd { get; private set; }
        public IBannerAd BannerAd { get; private set; }

        public INativeFullScreenAd NativeFullScreenAd { get; private set; }

        public IronSourceAdsSettings Settings => GameUpAdsConfig.Resolve(configOverride)?.ironSource;

#if LEVELPLAY_DEPENDENCIES_INSTALLED
        private const int MaxInitRetries = 5;
        private const float PreloadStaggerSeconds = 0.5f;

        private bool _isInitializing;
        private int _initAttempts;
#endif

        public void Initialize()
        {
#if LEVELPLAY_DEPENDENCIES_INSTALLED
            // InitializeAll có thể chạy lại (RetryInitializeAfterConsent) khi LevelPlay còn đang init: đăng ký handler
            // lần hai sẽ nhân đôi ad revenue.
            if (IsInitialized || _isInitializing) return;

            var settings = Settings;
            if (settings == null)
            {
                GULogger.Error("GameUp", "IronSourceNetwork: thiếu GameUpAdsConfig, bỏ qua init.");
                return;
            }
            if (string.IsNullOrWhiteSpace(settings.appKey))
            {
                GULogger.Error("GameUp", "IronSourceNetwork: chưa điền appKey, bỏ qua init.");
                return;
            }

            _isInitializing = true;
            _initAttempts = 0;

            Unity.Services.LevelPlay.LevelPlay.OnInitSuccess += OnLevelPlayInitSuccess;
            Unity.Services.LevelPlay.LevelPlay.OnInitFailed += OnLevelPlayInitFailed;
            // LevelPlay yêu cầu đăng ký ILRD TRƯỚC khi init, trễ hơn là lỡ impression đầu phiên.
            Unity.Services.LevelPlay.LevelPlay.OnImpressionDataReady += OnImpression;
            Unity.Services.LevelPlay.LevelPlay.Init(settings.appKey.Trim());
#endif
        }

        private void OnDestroy()
        {
#if LEVELPLAY_DEPENDENCIES_INSTALLED
            // Event static: không gỡ thì instance đã Destroy vẫn nhận impression (nhân đôi khi tắt Domain Reload).
            Unity.Services.LevelPlay.LevelPlay.OnInitSuccess -= OnLevelPlayInitSuccess;
            Unity.Services.LevelPlay.LevelPlay.OnInitFailed -= OnLevelPlayInitFailed;
            Unity.Services.LevelPlay.LevelPlay.OnImpressionDataReady -= OnImpression;
#endif
        }

#if LEVELPLAY_DEPENDENCIES_INSTALLED
        private void OnLevelPlayInitSuccess(Unity.Services.LevelPlay.LevelPlayConfiguration configuration) =>
            MainThreadDispatcher.Enqueue(CompleteInitialization);

        private void CompleteInitialization()
        {
            if (IsInitialized || this == null) return;

            _isInitializing = false;
            IsInitialized = true;
            GULogger.Log("GameUp", "IronSourceNetwork Initialized.");

            var units = Settings.units;
            InterstitialAd = new IronSourceInterstitialAd(units.interstitial);
            RewardedAd = new IronSourceRewardedAd(units.rewarded);
            BannerAd = new IronSourceBannerAd(units.banner);
            // LevelPlay không có App Open / native fullscreen.
            AppOpenAd = new DummyAppOpenAd();
            NativeFullScreenAd = new DummyNativeFullscreenAd();

            // Trước khi load: AdsManager phải gắn xong handler thì mới không lỡ callback của ad về sớm.
            OnInitialized?.Invoke(this);

            AdPreloadScheduler.Schedule(PreloadStaggerSeconds, InterstitialAd.LoadAll, RewardedAd.LoadAll, BannerAd.LoadAll);
        }

        private void OnLevelPlayInitFailed(Unity.Services.LevelPlay.LevelPlayInitError error) =>
            MainThreadDispatcher.Enqueue(() => RetryInitialization($"{error}"));

        /// <summary>Mở app lúc mất mạng là LevelPlay báo init lỗi và không tự thử lại — bỏ mặc thì cả phiên không có ad.</summary>
        private void RetryInitialization(string error)
        {
            if (IsInitialized || this == null) return;

            if (_initAttempts >= MaxInitRetries)
            {
                GULogger.Error("GameUp", $"IronSourceNetwork init THẤT BẠI sau {_initAttempts} lần thử lại: {error} — AdsManager dùng mạng kế tiếp.");
                return;
            }

            _initAttempts++;
            float delay = Mathf.Pow(2f, _initAttempts);
            GULogger.Warning("GameUp", $"IronSourceNetwork init lỗi: {error} — thử lại lần {_initAttempts} sau {delay}s.");
            TimerHelper.Schedule(delay, InitializeAgain);
        }

        private void InitializeAgain()
        {
            if (IsInitialized || this == null) return;
            Unity.Services.LevelPlay.LevelPlay.Init(Settings.appKey.Trim());
        }
#endif

        public void SetConsent(bool isConsent)
        {
#if LEVELPLAY_DEPENDENCIES_INSTALLED
            Unity.Services.LevelPlay.LevelPlay.SetConsent(isConsent);
#endif
        }

#if LEVELPLAY_DEPENDENCIES_INSTALLED
        private void OnImpression(Unity.Services.LevelPlay.LevelPlayImpressionData data)
        {
            // Event này về trên background thread: chỉ chép dữ liệu, phần còn lại chạy trên main thread.
            if (data == null || !data.Revenue.HasValue) return;
            var impression = new AdImpressionData
            {
                AdNetwork = data.AdNetwork,
                Mediation = MediationProvider.IronSource,
                AdUnit = data.MediationAdUnitName ?? data.MediationAdUnitId,
                // Placement của game (tham số ShowAd); InstanceName là tên line item trên dashboard LevelPlay.
                InstanceName = string.IsNullOrEmpty(data.Placement) ? data.InstanceName : data.Placement,
                AdFormat = data.AdFormat,
                Revenue = data.Revenue.Value
            };
            MainThreadDispatcher.Enqueue(() => AdsEvent.RaiseImpressionDataReady(impression));
        }
#endif

#if UNITY_EDITOR
        /// <summary>Xuất dữ liệu cũ trong prefab ra dạng settings mới (chỉ dùng cho công cụ migrate).</summary>
        public IronSourceAdsSettings ExportLegacySettings()
        {
            return new IronSourceAdsSettings
            {
                appKey = levelPlayAppKey,
                units = new AdUnitConfigSet
                {
                    banner = bannerConfig?.CloneMigrated() ?? new AdUnitConfig(),
                    interstitial = interstitialConfig?.CloneMigrated() ?? new AdUnitConfig(),
                    rewarded = rewardedConfig?.CloneMigrated() ?? new AdUnitConfig()
                }
            };
        }
#endif
    }
}
