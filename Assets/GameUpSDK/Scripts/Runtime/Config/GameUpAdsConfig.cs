using System;
using System.Collections.Generic;
using GameUp.Core;
using UnityEngine;

namespace GameUp.SDK
{
    /// <summary>Bộ 5 config cho 1 mediation network.</summary>
    [Serializable]
    public class AdUnitConfigSet
    {
        public AdUnitConfig banner = new AdUnitConfig();
        public AdUnitConfig interstitial = new AdUnitConfig();
        public AdUnitConfig rewarded = new AdUnitConfig();
        public AdUnitConfig appOpen = new AdUnitConfig();
        public AdUnitConfig nativeAd = new AdUnitConfig();
        public AdUnitConfig nativeOverlay = new AdUnitConfig();

        public AdUnitConfig Get(AdUnitType type)
        {
            switch (type)
            {
                case AdUnitType.Banner: return banner;
                case AdUnitType.Interstitial: return interstitial;
                case AdUnitType.RewardedVideo: return rewarded;
                case AdUnitType.AppOpen: return appOpen;
                case AdUnitType.NativeAd: return nativeAd;
                case AdUnitType.NativeOverlay: return nativeOverlay;
                default: return null;
            }
        }

        public IEnumerable<AdUnitConfig> All()
        {
            yield return banner;
            yield return interstitial;
            yield return rewarded;
            yield return appOpen;
            yield return nativeAd;
            yield return nativeOverlay;
        }

        public bool MigrateLegacyEntries()
        {
            bool changed = false;
            foreach (var config in All())
            {
                if (config != null) changed |= config.MigrateLegacyEntries();
            }
            return changed;
        }
    }

    /// <summary>Bản sao của enum GoogleMobileAds để config vẫn compile khi chưa cài AdMob.</summary>
    public enum ChildDirectedTreatment { Unspecified, False, True }

    /// <summary>Bản sao của enum GoogleMobileAds để config vẫn compile khi chưa cài AdMob.</summary>
    public enum UnderAgeOfConsent { Unspecified, False, True }

    /// <summary>Bản sao của MaxAdContentRating để config vẫn compile khi chưa cài AdMob.</summary>
    public enum AdContentRating { Unspecified, G, PG, T, MA }

    [Serializable]
    public class AdmobAdsSettings
    {
        [Tooltip("App ID AdMob (Android). Được đồng bộ sang GoogleMobileAdsSettings.asset khi bấm Save.")]
        public string appIdAndroid;

        [Tooltip("App ID AdMob (iOS). Được đồng bộ sang GoogleMobileAdsSettings.asset khi bấm Save.")]
        public string appIdIOS;

        [Tooltip("Danh sách device test (GAID / IDFA) để nhận test ads.")]
        public List<string> testDevices = new List<string>();

        [Tooltip("Mở Ad Inspector ngay sau khi init (chỉ dùng khi debug).")]
        public bool showMediationInspector;

        [Header("Tuân thủ — ghi vào RequestConfiguration lúc init")]
        [Tooltip("COPPA: đặt True nếu app hướng tới trẻ em. Unspecified = không khai báo.")]
        public ChildDirectedTreatment tagForChildDirectedTreatment = ChildDirectedTreatment.Unspecified;

        [Tooltip("GDPR: đặt True nếu user dưới tuổi đồng ý theo luật sở tại. Unspecified = không khai báo.")]
        public UnderAgeOfConsent tagForUnderAgeOfConsent = UnderAgeOfConsent.Unspecified;

        [Tooltip("Mức nội dung tối đa của creative (G/PG/T/MA). Nhiều nhà mạng dùng để lọc quảng cáo.")]
        public AdContentRating maxAdContentRating = AdContentRating.Unspecified;

        [Header("UMP — chỉ có tác dụng ở development build")]
        [Tooltip("Ép UMP coi thiết bị đang ở EEA để test consent form. Bị bỏ qua ở bản release.")]
        public bool umpDebugForceEea;

        [Tooltip("Hashed device ID cho UMP (UMP in ra trong log lần chạy đầu). KHÁC với testDevices ở trên — cái đó dùng cho ad request.")]
        public List<string> umpTestDeviceHashedIds = new List<string>();

        [Header("Preload sau init")]
        [Tooltip("Giãn cách (giây, realtime) giữa lệnh load của từng format ngay sau khi AdMob init " +
                 "(AppOpen → Inter → Rewarded → Banner → Native → NativeOverlay). 0 = load tất cả cùng một frame như cũ.")]
        [Min(0f)]
        public float preloadStaggerSeconds = 0.5f;

        public AdUnitConfigSet units = new AdUnitConfigSet();
        public NativeOverlayOptions nativeOverlayOptions = new NativeOverlayOptions();
    }

    [Serializable]
    public class MaxAdsSettings
    {
        [Tooltip("SDK Key của AppLovin MAX. Được đồng bộ sang AppLovinSettings.asset khi bấm Save và trước khi build.")]
        public string sdkKey;

        [Tooltip("Mở Mediation Debugger ngay sau khi init (chỉ dùng khi debug).")]
        public bool showMediationDebugger;

        [Tooltip("Log chi tiết của MAX (chỉ dùng khi debug).")]
        public bool verboseLogging;

        [Tooltip("Danh sách device test (GAID / IDFA) để nhận test ads từ MAX.")]
        public List<string> testDevices = new List<string>();

        [Header("Preload sau init")]
        [Tooltip("Giãn cách (giây, realtime) giữa lệnh load của từng format ngay sau khi MAX init " +
                 "(AppOpen → Inter → Rewarded → Banner). 0 = load tất cả cùng một frame.")]
        [Min(0f)]
        public float preloadStaggerSeconds = 0.5f;

        [Header("Banner")]
        [Tooltip("Màu nền banner. MAX yêu cầu nền đục để banner hoạt động đầy đủ; alpha = 0 thì không đặt nền.")]
        public Color bannerBackgroundColor = Color.black;

        [Header("IAP")]
        [Tooltip("Gửi lượt mua thẳng cho AppLovin. Chỉ bật khi chạy campaign AppLovin mà MMP KHÔNG chuyển event mua sang AppLovin; " +
                 "bật cả hai là đếm đôi doanh thu.")]
        public bool trackPurchasesToAppLovin;

        public AdUnitConfigSet units = new AdUnitConfigSet();
    }

    [Serializable]
    public class IronSourceAdsSettings
    {
        [Tooltip("App Key của IronSource LevelPlay.")]
        public string appKey;

        public AdUnitConfigSet units = new AdUnitConfigSet();
    }

    /// <summary>
    /// Nguồn sự thật duy nhất cho toàn bộ ID & thông số quảng cáo của dự án.
    /// Asset nằm trong project (Resources), KHÔNG nằm trong package, nên project nào
    /// cài SDK qua UPM cũng chỉ cần mở GameUp/SDK/Setup, điền ID rồi Save là chạy.
    /// </summary>
    [CreateAssetMenu(fileName = "GameUpAdsConfig", menuName = "GameUp/Ads Config", order = 0)]
    public class GameUpAdsConfig : ScriptableObject
    {
        public const string ResourceFolder = "GameUpSDK";
        public const string AssetName = "GameUpAdsConfig";

        /// <summary>Đường dẫn dùng cho Resources.Load (không có đuôi .asset).</summary>
        public const string ResourcePath = ResourceFolder + "/" + AssetName;

        [Header("Waterfall")]
        [Tooltip("Waterfall = dùng mọi mạng đã cài theo thứ tự ưu tiên. Single = chỉ mạng đầu danh sách tải và hiện ad, " +
                 "mạng khác không init nên không request (AdMob vẫn hiện CMP/GDPR).")]
        public MediationMode mediationMode = MediationMode.Waterfall;

        [Tooltip("Chỉ có tác dụng khi mediationMode = Single và mạng chính không phải AdMob: AdMob vẫn init nhưng CHỈ tải native " +
                 "(Native Ad, Native Overlay). ID inter / rewarded / banner / App Open của AdMob bị bỏ qua dù còn điền.")]
        public bool keepAdmobNative;

        [Tooltip("Thứ tự ưu tiên mạng quảng cáo. Index 0 là mạng chính, lỗi thì rớt xuống mạng kế tiếp. " +
                 "Chế độ Single chỉ dùng index 0.")]
        public List<MediationProvider> mediationPriority = new List<MediationProvider>
            { MediationProvider.Admob, MediationProvider.Max, MediationProvider.IronSource };

        [Tooltip("Tỉ lệ (%) biến toàn bộ vùng Native Ad thành CTA. Remote Config native_cta_click_rate ghi đè giá trị này. " +
                 "Lớn hơn 0 là ép bấm nhầm, vi phạm chính sách AdMob.")]
        [Range(0, 100)] public int nativeCtaClickRate;

        [Tooltip("Cho phép App Open Ad hiện ở lần mở app đầu tiên (cold start). Tắt = AOA chỉ hiện khi " +
                 "user quay lại app sau khi đã đưa xuống nền — an toàn hơn về chính sách AdMob.")]
        public bool appOpenOnColdStart;

        [Header("AdMob")] public AdmobAdsSettings admob = new AdmobAdsSettings();
        [Header("AppLovin MAX")] public MaxAdsSettings max = new MaxAdsSettings();
        [Header("IronSource LevelPlay")] public IronSourceAdsSettings ironSource = new IronSourceAdsSettings();

        /// <summary>AdMob chỉ phục vụ native, mọi format khác do mạng chính lo (xem <see cref="keepAdmobNative"/>).</summary>
        public bool IsAdmobNativeOnly(IList<MediationProvider> installed) =>
            keepAdmobNative && mediationMode == MediationMode.Single
                            && MediationPriority.Resolve(mediationPriority, installed, mediationMode, true).Count > 1;

        /// <summary>Ad unit AdMob được phép tải: đủ bộ, hoặc chỉ native khi <see cref="IsAdmobNativeOnly"/>.</summary>
        public AdUnitConfigSet GetActiveAdmobUnits(IList<MediationProvider> installed)
        {
            if (!IsAdmobNativeOnly(installed)) return admob.units;
            return new AdUnitConfigSet { nativeAd = admob.units.nativeAd, nativeOverlay = admob.units.nativeOverlay };
        }

        private static GameUpAdsConfig _instance;
        private static bool _lookedUp;

        /// <summary>Asset cấu hình của project. Null nếu chưa chạy Setup lần nào.</summary>
        public static GameUpAdsConfig Instance
        {
            get
            {
                if (_instance != null) return _instance;
                if (_lookedUp) return null;

                _lookedUp = true;
                _instance = Resources.Load<GameUpAdsConfig>(ResourcePath);

#if UNITY_EDITOR
                if (_instance == null) _instance = GameUpConfigLookup.FindInProject<GameUpAdsConfig>();
#endif
                if (_instance == null)
                {
                    GULogger.Error("GameUp",
                        $"Không tìm thấy {AssetName}. Mở menu GameUp/SDK/Setup rồi bấm 'Save Configuration' để tạo asset tại Resources/{ResourcePath}.asset");
                }
                return _instance;
            }
        }

        /// <summary>Ưu tiên asset override gắn trực tiếp trên network, nếu không có thì lấy asset chung.</summary>
        public static GameUpAdsConfig Resolve(GameUpAdsConfig overrideAsset)
        {
            return overrideAsset != null ? overrideAsset : Instance;
        }

        /// <summary>Xoá cache (editor gọi sau khi tạo/di chuyển asset).</summary>
        public static void ClearCache()
        {
            _instance = null;
            _lookedUp = false;
        }

        public bool MigrateLegacyEntries()
        {
            bool changed = false;
            changed |= admob.units.MigrateLegacyEntries();
            changed |= max.units.MigrateLegacyEntries();
            changed |= ironSource.units.MigrateLegacyEntries();
            return changed;
        }
    }
}
