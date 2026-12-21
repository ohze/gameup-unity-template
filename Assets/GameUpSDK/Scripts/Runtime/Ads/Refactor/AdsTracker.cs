using GameUp.Core;
using System.Collections.Generic;
using UnityEngine;

namespace GameUp.SDK
{
    public class AdsTracker : MonoBehaviour
    {
        private readonly Dictionary<object, object> _logParamCache = new Dictionary<object, object>(4);
        private readonly Dictionary<string, string> _afParamCache = new Dictionary<string, string>(1);
        private readonly Dictionary<string, int> _placementLevelCache = new Dictionary<string, int>();

        public void RegisterPlacementLevel(string where, int level)
        {
            _placementLevelCache[where] = level;
        }

        private int GetLevel(string where)
        {
            return _placementLevelCache.GetValueOrDefault(where, 0);
        }

        public void SubscribeToNetwork(IAdNetwork network)
        {
            string mediation = AdsEvent.GetMediationName(network.MediationProvider);

            SubscribeLoad(network.InterstitialAd, mediation, AdsEvent.InterStartLoad, AdsEvent.InterCompleteLoad, AdsEvent.InterLoadFail);
            SubscribeLoad(network.RewardedAd, mediation, AdsEvent.RewardStartLoad, AdsEvent.RewardCompleteLoad, AdsEvent.RewardLoadFail);
            SubscribeLoad(network.AppOpenAd, mediation, AdsEvent.AppOpenStartLoad, AdsEvent.AppOpenCompleteLoad, AdsEvent.AppOpenLoadFail);

            SubscribeShow(network.InterstitialAd, mediation, AdsEvent.AdTypeInterstitial);
            SubscribeShow(network.RewardedAd, mediation, AdsEvent.AdTypeRewardedVideo);
            SubscribeShow(network.BannerAd, mediation, AdsEvent.AdTypeBanner);
            SubscribeShow(network.AppOpenAd, mediation, AdsEvent.AdTypeAppOpen);
            SubscribeShow(network.NativeFullScreenAd, mediation, AdsEvent.AdTypeNativeAd);

            if (network.InterstitialAd != null)
            {
                network.InterstitialAd.OnAdDisplayed += HandleInterDisplayed;
                network.InterstitialAd.OnAdDisplayFailed += HandleInterDisplayFailed;
            }

            if (network.RewardedAd != null)
            {
                network.RewardedAd.OnAdDisplayed += HandleRewardDisplayed;
                network.RewardedAd.OnAdDisplayFailed += HandleRewardDisplayFailed;
            }
        }

        private void SubscribeLoad(IAdFormat format, string mediation, string startEvent, string completeEvent, string failEvent)
        {
            if (format == null) return;
            if (format is BaseAdFormat baseFormat)
                baseFormat.OnAdRequested += where => LogAdsLoad(startEvent, mediation, null);
            format.OnAdLoaded += where => LogAdsLoad(completeEvent, mediation, null);
            format.OnAdLoadFailed += (where, error) => LogAdsLoad(failEvent, mediation, error);
        }

        /// <summary>ads_show_success / ads_show_fail cho mọi định dạng — đoạn cuối của funnel ads_request → ads_available.</summary>
        private void SubscribeShow(IAdFormat format, string mediation, string adType)
        {
            if (format == null) return;
            format.OnAdDisplayed += where => LogAdsEventManager(AdsEvent.AdsShowSuccess, adType, where, null, mediation);
            format.OnAdDisplayFailed += (where, error) => LogAdsEventManager(AdsEvent.AdsShowFail, adType, where, error, mediation);
        }

        /// <summary>
        /// Bước đầu của funnel video_ads_*: gọi mỗi lần game yêu cầu show inter / rewarded. Thiếu bước này thì
        /// <c>video_ads_started</c> bị chặn vì chưa có phiên available.
        /// </summary>
        public void LogVideoAdsRequested(string adType, string where, bool isAvailable)
        {
            VideoAdsAppMetricaTracker.BeginShowSession(where, adType, isAvailable);
            GameUpAnalytics.LogVideoAdsAvailable(adType, where,
                isAvailable ? AppMetricaEvent.ResultSuccess : AppMetricaEvent.ResultNotAvailable,
                VideoAdsAppMetricaTracker.HasInternetConnection());
        }

        private void HandleInterDisplayed(string where)
        {
            int level = GetLevel(where);
            LogAdsEvent(AdsEvent.InterShow, where, AdsEvent.AfInterShow);
            LogAdsEventWithLevel(AdsEvent.InterShowComplete, where, level, AdsEvent.AfInterDisplayed);
            LogVideoAdsDisplayed(AppMetricaEvent.AdTypeInterstitial, where);
        }

        private void HandleInterDisplayFailed(string where, string error)
        {
            LogVideoAdsDisplayFailed(AppMetricaEvent.AdTypeInterstitial, where);
        }

        private void HandleRewardDisplayed(string where)
        {
            int level = GetLevel(where);
            LogAdsEvent(AdsEvent.RewardShow, where, AdsEvent.AfRewardShow);
            LogAdsEventWithLevel(AdsEvent.RewardShowComplete, where, level, AdsEvent.AfRewardDisplayed);
            LogVideoAdsDisplayed(AppMetricaEvent.AdTypeRewarded, where);
        }

        private void HandleRewardDisplayFailed(string where, string error)
        {
            LogVideoAdsDisplayFailed(AppMetricaEvent.AdTypeRewarded, where);
        }

        private static void LogVideoAdsDisplayed(string adType, string where)
        {
            bool hasConnection = VideoAdsAppMetricaTracker.HasInternetConnection();
            GameUpAnalytics.LogVideoAdsStarted(adType, where, AppMetricaEvent.ResultStart, hasConnection);
            GameUpAnalytics.LogVideoAdsWatch(adType, where, AppMetricaEvent.ResultWatched, hasConnection);
        }

        private static void LogVideoAdsDisplayFailed(string adType, string where)
        {
            GameUpAnalytics.LogVideoAdsStarted(adType, where, AppMetricaEvent.ResultFailed, VideoAdsAppMetricaTracker.HasInternetConnection());
        }

        private void LogAdsLoad(string eventName, string mediation, string error)
        {
            _logParamCache.Clear();
            _logParamCache[AdsEvent.ParamMediation] = mediation;
            if (!string.IsNullOrEmpty(error)) _logParamCache[AdsEvent.ParamSource] = error;
            FirebaseUtils.LogEventsAPI(eventName, _logParamCache);
        }

        private void LogAdsEvent(string eventName, string where, string appsFlyerEventName)
        {
            FirebaseUtils.LogEvent(eventName, AdsEvent.ParamWhere, string.IsNullOrEmpty(where) ? null : where);
            if (string.IsNullOrEmpty(where)) return;

            _afParamCache[AdsEvent.ParamAfLevel] = where;
            GameUpAnalytics.LogMmp(appsFlyerEventName, _afParamCache);
        }

        private void LogAdsEventWithLevel(string eventName, string where, int level, string appsFlyerEventName)
        {
            _logParamCache.Clear();
            _logParamCache[AdsEvent.ParamWhere] = where ?? "";
            _logParamCache[AdsEvent.ParamLevel] = level.ToString();
            FirebaseUtils.LogEventsAPI(eventName, _logParamCache);

            _afParamCache[AdsEvent.ParamAfLevel] = level.ToString();
            GameUpAnalytics.LogMmp(appsFlyerEventName, _afParamCache);
        }

        public void LogAdsEventManager(string eventName, string adType, string placement, string failReason = null, string mediation = null)
        {
            _logParamCache.Clear();
            _logParamCache[AdsEvent.ParamAdType] = adType;
            _logParamCache[AdsEvent.ParamPlacement] = placement ?? "";
            if (!string.IsNullOrEmpty(failReason)) _logParamCache[AdsEvent.ParamSource] = failReason;
            if (!string.IsNullOrEmpty(mediation)) _logParamCache[AdsEvent.ParamMediation] = mediation;

            FirebaseUtils.LogEventsAPI(eventName, _logParamCache);
            GULogger.Log($"[GameUp] AdsTracker Event: {eventName} | type={adType} | place={placement} | mediation={mediation} | failReason={failReason}");
        }
    }
}
