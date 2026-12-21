using System;
using GameUp.Core;

namespace GameUp.SDK
{
    /// <summary>
    /// DTO for ad impression data (ARM). Used when forwarding IronSource/LevelPlay impression data to GameUpAnalytics.
    /// </summary>
    public class AdImpressionData
    {
        /// <summary>Mạng thực sự phục vụ impression (vd "AppLovin", "Google AdMob", "ironSource"). Không dùng để suy ra mediation.</summary>
        public string AdNetwork { get; set; }

        /// <summary>Mediation đã phục vụ impression — quyết định source ad revenue gửi MMP (Adjust / AppsFlyer). None = không rõ.</summary>
        public MediationProvider Mediation { get; set; }

        /// <summary>Chỉ để debug: ad source thật trong AdMob mediation (vd "Liftoff Monetize"). Null khi
        /// <see cref="AdsEvent.CaptureAdSource"/> tắt hoặc SDK không cho biết. KHÔNG gửi lên analytics / MMP.</summary>
        public string DebugAdSource { get; set; }
        public string AdUnit { get; set; }
        public string InstanceName { get; set; }
        public string AdFormat { get; set; }
        public double? Revenue { get; set; }

        /// <summary>Mã tiền tệ ISO 4217 của <see cref="Revenue"/>. Để trống = USD (MAX / LevelPlay luôn trả USD).</summary>
        public string Currency { get; set; }

        public string ResolvedCurrency => string.IsNullOrWhiteSpace(Currency) ? "USD" : Currency.Trim().ToUpperInvariant();

        /// <summary>Định dạng đã chuẩn hoá (<see cref="AdFormatName"/>) — giá trị gửi lên analytics / MMP thay cho <see cref="AdFormat"/> thô.</summary>
        public string FormatName => AdFormatName.Normalize(AdFormat);

        /// <summary>
        /// false khi mediation không biết giá trị: MAX trả -1, một số adapter trả NaN. Gửi lên sẽ trừ vào doanh thu hoặc
        /// bị dashboard loại cả event. Doanh thu 0 vẫn hợp lệ (impression có thật, chỉ là không có giá).
        /// </summary>
        public bool HasValidRevenue => Revenue.HasValue && Revenue.Value >= 0d
                                                        && !double.IsNaN(Revenue.Value) && !double.IsInfinity(Revenue.Value);

        /// <summary>Impression do mạng AdMob phục vụ, kể cả khi AdMob chạy bên trong MAX / LevelPlay.</summary>
        public bool IsServedByAdmob => Mediation == MediationProvider.Admob
                                       || (AdNetwork != null && AdNetwork.IndexOf("admob", StringComparison.OrdinalIgnoreCase) >= 0);
    }

    /// <summary>
    /// Centralized Firebase event names and parameter names for ads logging.
    /// PascalCase for identifiers, snake_case for values.
    /// </summary>
    public static class AdsEvent
    {
        /// <summary>
        /// Fired when an ad impression with revenue is ready (e.g. IronSource/LevelPlay OnAdInfoChanged with revenue).
        /// Subscribe in AdsManager and pass to GameUpAnalytics.LogAdImpression.
        /// </summary>
        public static event Action<AdImpressionData> OnImpressionDataReady;
        public static event Action<string, string> OnBannerSwap;
        
        /// <summary>Bật để AdMob đọc thêm <see cref="AdImpressionData.DebugAdSource"/>. Mặc định tắt: build thật không gọi thêm API native.</summary>
        public static bool CaptureAdSource { get; set; }

        /// <summary>Gọi từng listener riêng: listener của game ném lỗi không được làm mất phần log doanh thu chạy sau nó.</summary>
        internal static void RaiseImpressionDataReady(AdImpressionData data)
        {
            if (OnImpressionDataReady == null) return;
            if (!data.HasValidRevenue)
            {
                GULogger.Warning("GameUp", $"Bỏ qua ad revenue không hợp lệ: {data.Revenue} | {data.AdNetwork} | {data.AdUnit}");
                return;
            }

            foreach (var listener in OnImpressionDataReady.GetInvocationList())
            {
                try
                {
                    ((Action<AdImpressionData>)listener).Invoke(data);
                }
                catch (Exception e)
                {
                    GULogger.Exception(e, "GameUp.Ads OnImpressionDataReady");
                }
            }
        }

        internal static void RaiseBannerSwap(string lastWhere, string currentWhere) => OnBannerSwap?.Invoke(lastWhere, currentWhere);

        /// <summary>Giá trị param <see cref="ParamMediation"/>: mediation đã nạp / hiện quảng cáo.</summary>
        public static string GetMediationName(MediationProvider provider)
        {
            return provider switch
            {
                MediationProvider.Admob => "admob",
                MediationProvider.Max => "max",
                MediationProvider.IronSource => "levelplay",
                _ => "unknown",
            };
        }

        // Interstitial Events
        public const string InterStartLoad = "ad_inter_start_load";
        public const string InterCompleteLoad = "ad_inter_complete_load";
        public const string InterLoadFail = "ad_inter_load_fail";
        public const string InterShow = "ad_inter_show";
        public const string InterShowComplete = "ad_inter_show_complete";

        // Rewarded Events
        public const string RewardStartLoad = "ad_rewarded_start_load";
        public const string RewardCompleteLoad = "ad_rewarded_complete_load";
        public const string RewardLoadFail = "ad_rewarded_load_fail";
        public const string RewardShow = "ad_rewarded_show";
        public const string RewardShowComplete = "ad_rewarded_show_complete";

        // App Open Events
        public const string AppOpenStartLoad = "ad_app_open_start_load";
        public const string AppOpenCompleteLoad = "ad_app_open_complete_load";
        public const string AppOpenLoadFail = "ad_app_open_load_fail";

        // Manager / waterfall events (AdsManager)
        public const string AdsRequest = "ads_request";
        public const string AdsAvailable = "ads_available";
        public const string AdsShowSuccess = "ads_show_success";
        public const string AdsShowFail = "ads_show_fail";

        // AppsFlyer Events
        public const string AfInterShow = "af_inters_show";
        public const string AfInterDisplayed = "af_inters_displayed";
        public const string AfRewardShow = "af_rewarded_show";
        public const string AfRewardDisplayed = "af_rewarded_displayed";

        // Parameters
        public const string ParamWhere = "where";
        public const string ParamLevel = "level";
        public const string ParamSource = "source";
        public const string ParamAdType = "ad_type";
        public const string ParamPlacement = "placement";
        public const string ParamAfLevel = "af_level";
        public const string ParamMediation = "mediation";

        // Ad type values (for ParamAdType / placement context)
        public const string AdTypeBanner = "banner";
        public const string AdTypeInterstitial = "interstitial";
        public const string AdTypeRewardedVideo = "rewarded_video";
        public const string AdTypeAppOpen = "app_open";
        public const string AdTypeNativeAd = "native_ad";
    }
}
