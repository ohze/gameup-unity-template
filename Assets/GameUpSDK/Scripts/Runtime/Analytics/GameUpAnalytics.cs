using GameUp.Core;
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
#if FIREBASE_DEPENDENCIES_INSTALLED
using Firebase.Analytics;
#endif
#if APPSFLYER_DEPENDENCIES_INSTALLED && !GAMEUP_MMP_ADJUST
using AppsFlyerSDK;
#endif
#if FACEBOOK_DEPENDENCIES_INSTALLED && !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
using Facebook.Unity;
#endif

namespace GameUp.SDK
{
    /// <summary>
    /// Game analytics: Firebase (mặc định — mọi event đều log), MMP (AppsFlyer hoặc Adjust),
    /// AppMetrica (tùy chọn — chỉ gửi khi đã cài + bật <c>enableEventLogging</c>, không cài thì bỏ qua),
    /// GameAnalytics progression (Start / Complete / Fail) theo
    /// <see href="https://docs.gameanalytics.com/event-tracking-and-integrations/sdks-and-collection-api/game-engine-sdks/unity/event-tracking">GA Unity — Progression events</see>
    /// (world <c>main</c> → level → wave). Cần init GameAnalytics + keys trong scene.
    /// </summary>
    public static class GameUpAnalytics
    {
        /// <summary>Wave segment khi log theo cả level, chưa vào wave cụ thể.</summary>
        private const int GaWholeLevelWave = 0;

        private static string GaWavePart(int wave) => "w" + wave;

        private static void LogGameAnalyticsProgression(
            GaProgressionStatus status,
            int level,
            int wave,
            int? score = null,
            Dictionary<string, string> stringFields = null)
        {
            GameAnalyticsUtils.LogProgression(
                status,
                level.ToString(),
                GaWavePart(wave),
                null,
                score,
                stringFields);
        }

        public static void LogFirebase(string eventName, string paramName = null, string paramValue = null)
        {
            if (string.IsNullOrEmpty(eventName)) return;
            FirebaseUtils.LogEvent(eventName, paramName, paramValue);
        }

        public static void LogFirebaseParams(string eventName, Dictionary<string, string> param)
        {
            if (string.IsNullOrEmpty(eventName)) return;
            if (param == null || param.Count == 0) { FirebaseUtils.LogEventsAPI(eventName, null); return; }
            var fbParam = new Dictionary<object, object>();
            foreach (var p in param)
                if (p.Value != null) fbParam[p.Key] = p.Value;
            FirebaseUtils.LogEventsAPI(eventName, fbParam);
        }

        /// <summary>
        /// Event chuyển đổi gửi cho MMP (AppsFlyer hoặc Adjust — bên nào đã cài). Adjust chỉ gửi khi event
        /// có token trong GameUpSdkConfig.adjust.eventTokens.
        /// </summary>
        internal static void LogMmp(string eventName, Dictionary<string, string> eventValues = null)
        {
            if (string.IsNullOrEmpty(eventName)) return;
            AppsFlyerUtils.LogEvents(eventName, eventValues);
            AdjustAnalyticsUtils.LogEvent(eventName, eventValues);
        }

        private static void LogAppMetrica(string eventName, Dictionary<string, string> parameters = null)
        {
            if (string.IsNullOrEmpty(eventName)) return;
            AppMetricaUtils.LogEvent(eventName, parameters);
        }

        private static void LogAppMetrica(string eventName, string paramName, string paramValue)
        {
            if (string.IsNullOrEmpty(eventName)) return;
            Dictionary<string, string> p = null;
            if (!string.IsNullOrEmpty(paramName))
                p = new Dictionary<string, string> { [paramName] = paramValue ?? "" };
            AppMetricaUtils.LogEvent(eventName, p);
        }

        private static Dictionary<string, string> BuildVideoAdsParams(
            string adType,
            string placement,
            string result,
            bool hasConnection)
        {
            var p = new Dictionary<string, string>
            {
                [AppMetricaEvent.ParamAdType] = adType ?? "",
                [AppMetricaEvent.ParamPlacement] = placement ?? "",
                [AppMetricaEvent.ParamResult] = result ?? "",
                [AppMetricaEvent.ParamConnection] = hasConnection ? "true" : "false"
            };
            return p;
        }

        /// <summary>Funnel video_ads_*: Firebase luôn nhận, AppMetrica nhận thêm nếu đã cài.</summary>
        private static void LogVideoAdsEvent(string eventName, string adType, string placement, string result, bool hasConnection)
        {
            var p = BuildVideoAdsParams(adType, placement, result, hasConnection);
            LogFirebaseParams(eventName, p);
            LogAppMetrica(eventName, p);
        }

        /// <summary>video_ads_available — mỗi lần user request show (IDLE spec).</summary>
        public static void LogVideoAdsAvailable(string adType, string placement, string result, bool hasConnection)
        {
            if (!VideoAdsAppMetricaTracker.ShouldSendAvailable(placement, adType, result)) return;
            LogVideoAdsEvent(AppMetricaEvent.VideoAdsAvailable, adType, placement, result, hasConnection);
        }

        /// <summary>video_ads_started — khi ad bắt đầu hiển thị (chỉ sau available success).</summary>
        public static void LogVideoAdsStarted(string adType, string placement, string result, bool hasConnection)
        {
            if (!VideoAdsAppMetricaTracker.CanSendStarted(placement, adType)) return;
            LogVideoAdsEvent(AppMetricaEvent.VideoAdsStarted, adType, placement, result, hasConnection);
        }

        /// <summary>video_ads_watch — sau khi ad kết thúc (watched / canceled / failed).</summary>
        public static void LogVideoAdsWatch(string adType, string placement, string result, bool hasConnection)
        {
            LogVideoAdsEvent(AppMetricaEvent.VideoAdsWatch, adType, placement, result, hasConnection);
            VideoAdsAppMetricaTracker.ClearSession();
        }

        // ---------- Firebase: Virtual currency ----------

        /// <summary> start_level_1 - khi bắt đầu level 1 </summary>
        public static void LogStartLevel1()
        {
            LogFirebase(AnalyticsEvent.StartLevel1);
            LogAppMetrica(AnalyticsEvent.StartLevel1);
            LogGameAnalyticsProgression(GaProgressionStatus.Start, 1, GaWholeLevelWave);
        }

        public static void LogCompleteLevel1()
        {
            LogFirebase(AnalyticsEvent.CompleteLevel1);
            LogAppMetrica(AnalyticsEvent.CompleteLevel1);
            LogGameAnalyticsProgression(GaProgressionStatus.Complete, 1, GaWholeLevelWave);
        }

        /// <summary> earn_virtual_currency: virtual_currency_name, value, amount, source </summary>
        public static void LogEarnVirtualCurrency(string virtualCurrencyName, double value, string source)
        {
            LogVirtualCurrency(AnalyticsEvent.EarnVirtualCurrency, virtualCurrencyName, value, source, null, true);
        }

        /// <summary> earn_virtual_currency — overload string, <paramref name="value"/> phải parse được thành số (invariant culture). </summary>
        public static void LogEarnVirtualCurrency(string virtualCurrencyName, string value, string source)
        {
            LogVirtualCurrency(AnalyticsEvent.EarnVirtualCurrency, virtualCurrencyName,
                ParseVirtualCurrencyValue(AnalyticsEvent.EarnVirtualCurrency, value), source, null, true);
        }

        /// <summary>
        /// spend_virtual_currency: virtual_currency_name, amount, source, item_name.
        /// Số lượng đi qua <c>amount</c> chứ không phải <c>value</c>: event này đang được đánh dấu key event trong GA4,
        /// mà key event có <c>value</c> thì bắt buộc phải kèm <c>currency</c> (ISO 4217) — thiếu thì GA4 drop <c>value</c>
        /// và gắn <c>firebase_error=19</c>. Tiền ảo không phải doanh thu nên không thể đặt <c>currency</c>.
        /// Nhớ đăng ký <c>amount</c> làm custom metric trong GA4 để dùng được trong report.
        /// </summary>
        public static void LogSpendVirtualCurrency(string virtualCurrencyName, double value, string source, string itemName = null)
        {
            LogVirtualCurrency(AnalyticsEvent.SpendVirtualCurrency, virtualCurrencyName, value, source, itemName, false);
        }

        /// <summary> spend_virtual_currency — overload string, <paramref name="value"/> phải parse được thành số (invariant culture). </summary>
        public static void LogSpendVirtualCurrency(string virtualCurrencyName, string value, string source, string itemName = null)
        {
            LogVirtualCurrency(AnalyticsEvent.SpendVirtualCurrency, virtualCurrencyName,
                ParseVirtualCurrencyValue(AnalyticsEvent.SpendVirtualCurrency, value), source, itemName, false);
        }

        /// <summary>
        /// <c>value</c> là reserved param của GA4 và bắt buộc kiểu số — gửi dạng string sẽ bị Firebase drop kèm
        /// <c>firebase_error</c> / <c>error_value=value</c>, nên Firebase nhận <c>Parameter</c> số thật thay vì đi qua
        /// <see cref="LogFirebaseParams"/> (vốn ép mọi param về string). <c>amount</c> luôn được gửi để hai event dùng
        /// chung một metric; <paramref name="sendValueParam"/> quyết định có gửi kèm <c>value</c> chuẩn GA4 hay không.
        /// </summary>
        private static void LogVirtualCurrency(string eventName, string virtualCurrencyName, double? value, string source,
            string itemName, bool sendValueParam)
        {
            string currencyName = virtualCurrencyName ?? "";
            string sourceName = source ?? "";

#if FIREBASE_DEPENDENCIES_INSTALLED
            var fbParams = new List<Parameter>
            {
                new Parameter(AnalyticsEvent.ParamVirtualCurrencyName, currencyName),
                new Parameter(AnalyticsEvent.ParamSource, sourceName)
            };
            if (value.HasValue)
            {
                fbParams.Add(new Parameter(AnalyticsEvent.ParamAmount, value.Value));
                if (sendValueParam) fbParams.Add(new Parameter(AnalyticsEvent.ParamValue, value.Value));
            }
            if (!string.IsNullOrEmpty(itemName)) fbParams.Add(new Parameter(AnalyticsEvent.ParamItemName, itemName));
            FirebaseUtils.LogEvent(eventName, fbParams.ToArray());
#endif

            var p = new Dictionary<string, string>
            {
                [AnalyticsEvent.ParamVirtualCurrencyName] = currencyName,
                [AnalyticsEvent.ParamSource] = sourceName
            };
            if (value.HasValue)
            {
                string amountText = value.Value.ToString(CultureInfo.InvariantCulture);
                p[AnalyticsEvent.ParamAmount] = amountText;
                if (sendValueParam) p[AnalyticsEvent.ParamValue] = amountText;
            }
            if (!string.IsNullOrEmpty(itemName)) p[AnalyticsEvent.ParamItemName] = itemName;
            LogAppMetrica(eventName, p);
        }

        /// <summary>Bỏ hẳn param <c>value</c> khi không parse được, thay vì gửi chuỗi rác cho Firebase.</summary>
        private static double? ParseVirtualCurrencyValue(string eventName, string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            if (double.TryParse(value, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out var parsed))
                return parsed;

            Debug.LogWarning($"[GameUpAnalytics] {eventName}: value '{value}' không phải số hợp lệ, bỏ qua param 'value'.");
            return null;
        }

        // ---------- Firebase: Loading ----------

        /// <summary> start_loading - khi bắt đầu loading </summary>
        public static void LogStartLoading()
        {
            LogFirebase(AnalyticsEvent.StartLoading);
            LogAppMetrica(AnalyticsEvent.StartLoading);
        }

        /// <summary> complete_loading - khi hoàn thành loading, vào màn hình home </summary>
        public static void LogCompleteLoading()
        {
            LogFirebase(AnalyticsEvent.CompleteLoading);
            LogAppMetrica(AnalyticsEvent.CompleteLoading);
        }

        // ---------- Level (Firebase + AppsFlyer af_level_achieved - chung mục đích) ----------

        /// <summary> level_start: level (từ 1), index (lần bắt đầu thứ bao nhiêu); GA progression: level → <c>w0</c>. </summary>
        public static void LogLevelStart(int level, int index)
        {
            var p = new Dictionary<string, string>
            {
                [AnalyticsEvent.ParamLevel] = level.ToString(),
                [AnalyticsEvent.ParamIndex] = index.ToString()
            };
            LogFirebaseParams(AnalyticsEvent.LevelStart, p);
            LogAppMetrica(AppMetricaEvent.LevelStart, p);
            AppMetricaUtils.SendEventsBuffer();
            LogGameAnalyticsProgression(GaProgressionStatus.Start, level, GaWholeLevelWave, stringFields: p);
        }

        /// <summary> level_fail: level, index, time; GA progression: level → <c>w0</c>. </summary>
        public static void LogLevelFail(int level, int index, float timeSeconds)
        {
            var p = new Dictionary<string, string>
            {
                [AnalyticsEvent.ParamLevel] = level.ToString(),
                [AnalyticsEvent.ParamIndex] = index.ToString(),
                [AnalyticsEvent.ParamTime] = timeSeconds.ToString("F0")
            };
            LogFirebaseParams(AnalyticsEvent.LevelFail, p);
            LogAppMetrica(AnalyticsEvent.LevelFail, p);
            LogGameAnalyticsProgression(GaProgressionStatus.Fail, level, GaWholeLevelWave, stringFields: p);
        }

        /// <summary> level_complete (Firebase) + af_level_achieved (AppsFlyer): level, index, time; optional af_score; GA progression: level → <c>w0</c>. </summary>
        public static void LogLevelComplete(int level, int index, float timeSeconds, int? score = null)
        {
            var fb = new Dictionary<string, string>
            {
                [AnalyticsEvent.ParamLevel] = level.ToString(),
                [AnalyticsEvent.ParamIndex] = index.ToString(),
                [AnalyticsEvent.ParamTime] = timeSeconds.ToString("F0")
            };
            LogFirebaseParams(AnalyticsEvent.LevelComplete, fb);
            LogAppMetrica(AnalyticsEvent.LevelComplete, fb);
            LogAppMetrica(AppMetricaEvent.LevelFinish, fb);
            AppMetricaUtils.SendEventsBuffer();

            var af = new Dictionary<string, string> { [AnalyticsEvent.ParamAfLevel] = level.ToString() };
            if (score.HasValue) af[AnalyticsEvent.ParamAfScore] = score.Value.ToString();
            LogMmp(AnalyticsEvent.AfLevelAchieved, af);

            var ga = new Dictionary<string, string>(fb);
            if (score.HasValue) ga[AnalyticsEvent.ParamAfScore] = score.Value.ToString();
            if (score.HasValue)
                LogGameAnalyticsProgression(GaProgressionStatus.Complete, level, GaWholeLevelWave, score.Value, ga);
            else
                LogGameAnalyticsProgression(GaProgressionStatus.Complete, level, GaWholeLevelWave, stringFields: ga);
        }

        // ---------- Firebase: Button ----------

        /// <summary> button_click: source (tên button, bao gồm vị trí) </summary>
        public static void LogButtonClick(string source)
        {
            LogFirebase(AnalyticsEvent.ButtonClick, AnalyticsEvent.ParamSource, source ?? "");
            LogAppMetrica(AnalyticsEvent.ButtonClick, AnalyticsEvent.ParamSource, source ?? "");
        }

        // ---------- Firebase: Wave ----------

        /// <summary> wave_start: level, wave; GA progression: level → <c>w</c>{wave}. </summary>
        public static void LogWaveStart(int level, int wave)
        {
            var p = new Dictionary<string, string>
            {
                [AnalyticsEvent.ParamLevel] = level.ToString(),
                [AnalyticsEvent.ParamWave] = wave.ToString()
            };
            LogFirebaseParams(AnalyticsEvent.WaveStart, p);
            LogAppMetrica(AnalyticsEvent.WaveStart, p);
            LogGameAnalyticsProgression(GaProgressionStatus.Start, level, wave, stringFields: p);
        }

        /// <summary> wave_fail: level, wave; GA progression: level → <c>w</c>{wave}. </summary>
        public static void LogWaveFail(int level, int wave)
        {
            var p = new Dictionary<string, string>
            {
                [AnalyticsEvent.ParamLevel] = level.ToString(),
                [AnalyticsEvent.ParamWave] = wave.ToString()
            };
            LogFirebaseParams(AnalyticsEvent.WaveFail, p);
            LogAppMetrica(AnalyticsEvent.WaveFail, p);
            LogGameAnalyticsProgression(GaProgressionStatus.Fail, level, wave, stringFields: p);
        }

        /// <summary> wave_complete: level, wave; GA progression: level → <c>w</c>{wave}. </summary>
        public static void LogWaveComplete(int level, int wave)
        {
            var p = new Dictionary<string, string>
            {
                [AnalyticsEvent.ParamLevel] = level.ToString(),
                [AnalyticsEvent.ParamWave] = wave.ToString()
            };
            LogFirebaseParams(AnalyticsEvent.WaveComplete, p);
            LogAppMetrica(AnalyticsEvent.WaveComplete, p);
            LogGameAnalyticsProgression(GaProgressionStatus.Complete, level, wave, stringFields: p);
        }

        // ---------- MMP only (AppsFlyer / Adjust) ----------

        /// <summary> af_complete_registration: af_registration_method </summary>
        public static void LogCompleteRegistration(string registrationMethod)
        {
            var p = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(registrationMethod))
                p[AnalyticsEvent.ParamAfRegistrationMethod] = registrationMethod;
            LogMmp(AnalyticsEvent.AfCompleteRegistration, p.Count > 0 ? p : null);
        }

        /// <summary>
        /// Một lượt mua thành công: af_purchase (AppsFlyer / Adjust / Firebase / AppMetrica), in_app_purchase có giá trị (Firebase, xem
        /// <see cref="ShouldLogPurchaseRevenueToFirebase"/>), Revenue (AppMetrica) và Purchase (Facebook). Mỗi nơi nhận chạy độc lập.
        /// </summary>
        /// <param name="purchasePrice">Số thập phân dùng dấu chấm ("1.99"), KHÔNG phải chuỗi giá đã localize ("1,99 €").</param>
        /// <param name="level">Level đang chơi khi mua (Firebase / AppsFlyer / Facebook params).</param>
        /// <param name="receipt">Receipt gốc của Unity IAP; chỉ dùng để AppLovin xác thực khi bật gửi IAP thẳng cho AppLovin.</param>
        public static void LogPurchase(string currencyCode, int quantity, string contentId, string purchasePrice, string orderId,
            string registrationMethod = null, string customerUserId = null, int? level = null, string receipt = null)
        {
            string currency = string.IsNullOrWhiteSpace(currencyCode) ? "USD" : currencyCode.Trim().ToUpperInvariant();
            bool hasRevenue = double.TryParse(
                purchasePrice,
                NumberStyles.Float | NumberStyles.AllowThousands,
                CultureInfo.InvariantCulture,
                out double revenue);
            string revenueText = revenue.ToString(CultureInfo.InvariantCulture);
            if (!hasRevenue)
                GULogger.Warning("GameUp", $"LogPurchase: giá '{purchasePrice}' của '{contentId}' không phải số — doanh thu lượt mua này gửi đi là 0.");

            var afParams = new Dictionary<string, string>
            {
                ["af_currency"] = currency,
                [AnalyticsEvent.ParamAfQuantity] = quantity.ToString(),
                [AnalyticsEvent.ParamAfContentId] = contentId ?? "",
                [AnalyticsEvent.ParamAfOrderId] = orderId ?? "",
                ["af_revenue"] = revenueText
            };
            AddOptionalPurchaseParams(afParams, registrationMethod, customerUserId, level);

            var firebaseParams = new Dictionary<string, string>
            {
                [AnalyticsEvent.ParamAfCurrencyCode] = currency,
                [AnalyticsEvent.ParamAfQuantity] = quantity.ToString(),
                [AnalyticsEvent.ParamAfContentId] = contentId ?? "",
                [AnalyticsEvent.ParamAfPurchasePrice] = hasRevenue ? revenueText : purchasePrice ?? "",
                [AnalyticsEvent.ParamAfOrderId] = orderId ?? ""
            };
            AddOptionalPurchaseParams(firebaseParams, registrationMethod, customerUserId, level);

            SendSafely(() => LogPurchaseToAppsFlyer(afParams), "IAP → AppsFlyer");
            SendSafely(() => AdjustAnalyticsUtils.LogPurchase(AnalyticsEvent.AfPurchase, revenue, currency, orderId, contentId, afParams), "IAP → Adjust");
            SendSafely(() => LogFirebaseParams(AnalyticsEvent.AfPurchase, firebaseParams), "IAP → Firebase");
            if (revenue > 0d)
                SendSafely(() => LogPurchaseRevenueToFirebase(revenue, currency, quantity, contentId, orderId), "IAP revenue → Firebase");
            SendSafely(() => AppMetricaUtils.LogAfPurchaseEvent(afParams), "IAP → AppMetrica");
            SendSafely(() => AppMetricaUtils.LogPurchaseRevenue(currency, quantity, contentId, purchasePrice, orderId, level), "IAP revenue → AppMetrica");
            if (hasRevenue)
                SendSafely(() => LogPurchaseToFacebook(revenue, currency, quantity, contentId, orderId, customerUserId, level), "IAP → Facebook");
            SendSafely(() => AppLovinPurchaseTracker.Track(revenue, currency, contentId, orderId, receipt), "IAP → AppLovin");

            GULogger.Log("GameUp", $"IAP: {revenueText} {currency} | {contentId} | x{quantity} | order={orderId}");
        }

        private static void AddOptionalPurchaseParams(Dictionary<string, string> target, string registrationMethod, string customerUserId, int? level)
        {
            if (!string.IsNullOrEmpty(registrationMethod)) target[AnalyticsEvent.ParamAfRegistrationMethod] = registrationMethod;
            if (!string.IsNullOrEmpty(customerUserId)) target[AnalyticsEvent.ParamAfCustomerUserId] = customerUserId;
            if (level.HasValue) target[AnalyticsEvent.ParamLevel] = level.Value.ToString();
        }

        private static void LogPurchaseToAppsFlyer(Dictionary<string, string> afParams)
        {
            if (AppsFlyerUtils.ShouldSkipManualPurchaseRevenueEvent())
            {
                GULogger.Log("GameUp", "Bỏ qua af_purchase gửi tay trên iOS: ROI360 Purchase Connector đã tự log.");
                return;
            }
            AppsFlyerUtils.LogEvents(AnalyticsEvent.AfPurchase, afParams);
        }

        /// <summary>
        /// Android: Google tự log <c>in_app_purchase</c> khi Firebase liên kết Google Play. iOS: Unity IAP v5 dùng StoreKit 2,
        /// Firebase KHÔNG tự thu được. Vì vậy mặc định chỉ iOS log tay; hai nơi cùng log là đếm đôi doanh thu.
        /// </summary>
        public static bool ShouldLogPurchaseRevenueToFirebase(bool isIOS, GameUpSdkConfig config)
        {
            if (config == null) return isIOS;
            return isIOS ? config.logIapRevenueToFirebaseIOS : config.logIapRevenueToFirebaseAndroid;
        }

        private static void LogPurchaseRevenueToFirebase(double revenue, string currency, int quantity, string productId, string orderId)
        {
#if FIREBASE_DEPENDENCIES_INSTALLED
            if (!ShouldLogPurchaseRevenueToFirebase(Application.platform == RuntimePlatform.IPhonePlayer, GameUpSdkConfig.Instance)) return;
            FirebaseUtils.RunWhenReady(() => FirebaseUtils.LogEvent(AnalyticsEvent.InAppPurchase, new[]
            {
                new Parameter(AnalyticsEvent.ParamValue, revenue),
                new Parameter(AnalyticsEvent.ParamCurrency, currency),
                new Parameter(AnalyticsEvent.ParamQuantity, (long)quantity),
                new Parameter(AnalyticsEvent.ParamProductId, productId ?? ""),
                new Parameter(AnalyticsEvent.ParamTransactionId, orderId ?? "")
            }));
#endif
        }

        private static void LogPurchaseToFacebook(double revenue, string currency, int quantity, string contentId, string orderId,
            string customerUserId, int? level)
        {
#if FACEBOOK_DEPENDENCIES_INSTALLED && !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
            if (!FacebookSdkBootstrap.IsInitialized)
                FacebookSdkBootstrap.TryInitialize();

            if (!FB.IsInitialized)
            {
                GULogger.Warning("GameUp", $"Bỏ qua FB.LogPurchase '{contentId}': Facebook SDK chưa init.");
                return;
            }

            var fbParams = new Dictionary<string, object>
            {
                [AnalyticsEvent.ParamAfContentId] = contentId ?? "",
                [AnalyticsEvent.ParamAfOrderId] = orderId ?? "",
                [AnalyticsEvent.ParamAfQuantity] = quantity.ToString()
            };
            if (!string.IsNullOrEmpty(customerUserId)) fbParams[AnalyticsEvent.ParamAfCustomerUserId] = customerUserId;
            if (level.HasValue) fbParams[AnalyticsEvent.ParamLevel] = level.Value.ToString();
            FB.LogPurchase((decimal)revenue, currency, fbParams);
#endif
        }

        /// <summary>Một SDK ném lỗi không được làm các SDK còn lại mất doanh thu.</summary>
        internal static void SendSafely(Action send, string target)
        {
            try
            {
                send();
            }
            catch (Exception e)
            {
                GULogger.Exception(e, $"GameUp {target}");
            }
        }

        /// <summary>
        /// Set Customer User ID cho MMP: AppsFlyer CUID (khớp dữ liệu ROI360) hoặc global callback parameter của Adjust.
        /// </summary>
        public static void SetCustomerUserId(string userId)
        {
            AppsFlyerUtils.SetCustomerUserId(userId);
            AdjustAnalyticsUtils.SetCustomerUserId(userId);
        }

        /// <summary> af_tutorial_completion </summary>
        public static void LogTutorialCompletion(bool success, string tutorialId = null)
        {
            var p = new Dictionary<string, string> { [AnalyticsEvent.ParamAfSuccess] = success.ToString().ToLowerInvariant() };
            if (!string.IsNullOrEmpty(tutorialId)) p[AnalyticsEvent.ParamAfTutorialId] = tutorialId;
            LogMmp(AnalyticsEvent.AfTutorialCompletion, p);
        }

        /// <summary> af_achievement_unlocked </summary>
        public static void LogAchievementUnlocked(string contentId, int? level = null)
        {
            var p = new Dictionary<string, string> { [AnalyticsEvent.ParamContentId] = contentId ?? "" };
            if (level.HasValue) p[AnalyticsEvent.ParamAfLevel] = level.Value.ToString();
            LogMmp(AnalyticsEvent.AfAchievementUnlocked, p);
        }

        // ---------- Firebase: Ad Revenue Measurement (ARM) ----------

#if APPSFLYER_DEPENDENCIES_INSTALLED && !GAMEUP_MMP_ADJUST
        /// <summary>MediationNetwork của AppsFlyer = mediation đã phục vụ impression (AdNetwork chỉ là ad network con).</summary>
        private static MediationNetwork GetAppsFlyerMediationNetwork(AdImpressionData data)
        {
            return data.Mediation switch
            {
                MediationProvider.Admob => MediationNetwork.GoogleAdMob,
                MediationProvider.Max => MediationNetwork.ApplovinMax,
                MediationProvider.IronSource => MediationNetwork.IronSource,
                _ => MediationNetwork.Custom,
            };
        }
#endif

        /// <summary>ad_platform của Firebase ARM là tên mediation (trước đây gửi cứng chuỗi "mediation").</summary>
        private static string GetFirebaseAdPlatform(MediationProvider mediation)
        {
            return mediation switch
            {
                MediationProvider.Admob => "AdMob",
                MediationProvider.Max => "AppLovin",
                MediationProvider.IronSource => "ironSource",
                _ => "mediation",
            };
        }

        /// <summary>
        /// Logs ad_impression to Firebase for Ad Revenue Measurement (ARM).
        /// Also logs ad revenue to the MMP (AppsFlyer LogAdRevenue / Adjust TrackAdRevenue).
        /// Mỗi nơi nhận chạy độc lập: một SDK ném lỗi không làm các SDK còn lại mất impression.
        /// </summary>
        public static void LogAdImpression(AdImpressionData data)
        {
            if (data == null || !data.HasValidRevenue) return;

            SendSafely(() => LogAdImpressionToFirebase(data), "ad revenue → Firebase");
            SendSafely(() => LogAdRevenueToAppsFlyer(data), "ad revenue → AppsFlyer");
            SendSafely(() => AdjustAnalyticsUtils.LogAdRevenue(data), "ad revenue → Adjust");
            SendSafely(() => AppMetricaUtils.LogAdRevenue(data), "ad revenue → AppMetrica");
            GULogger.Log("GameUp", $"Ad impression: {data.Revenue.Value.ToString("0.########", CultureInfo.InvariantCulture)} {data.ResolvedCurrency} | {data.FormatName} | {data.AdNetwork} | {data.InstanceName}");
        }

        /// <summary>
        /// false khi project đã liên kết AdMob ↔ Firebase: Google tự log <c>ad_impression</c> cho ad do AdMob phục vụ,
        /// log tay thêm sẽ nhân đôi doanh thu (tROAS trên Google Ads học sai giá trị).
        /// </summary>
        public static bool ShouldLogImpressionToFirebase(AdImpressionData data, bool isAdmobLinkedToFirebase)
        {
            return !isAdmobLinkedToFirebase || !data.IsServedByAdmob;
        }

        private static void LogAdImpressionToFirebase(AdImpressionData data)
        {
#if FIREBASE_DEPENDENCIES_INSTALLED
            var config = GameUpSdkConfig.Instance;
            if (!ShouldLogImpressionToFirebase(data, config != null && config.isAdmobLinkedToFirebase)) return;
            FirebaseUtils.RunWhenReady(() => FirebaseUtils.LogEvent(FirebaseAnalytics.EventAdImpression, BuildImpressionParameters(data)));
#endif
        }

#if FIREBASE_DEPENDENCIES_INSTALLED
        private static Parameter[] BuildImpressionParameters(AdImpressionData data)
        {
            return new[]
            {
                new Parameter(FirebaseAnalytics.ParameterAdPlatform, GetFirebaseAdPlatform(data.Mediation)),
                new Parameter(FirebaseAnalytics.ParameterAdSource, data.AdNetwork ?? "unknown"),
                new Parameter(FirebaseAnalytics.ParameterAdUnitName, data.AdUnit ?? ""),
                new Parameter(FirebaseAnalytics.ParameterAdFormat, data.FormatName),
                new Parameter(AdsEvent.ParamPlacement, data.InstanceName ?? ""),
                new Parameter(FirebaseAnalytics.ParameterCurrency, data.ResolvedCurrency),
                new Parameter(FirebaseAnalytics.ParameterValue, data.Revenue.Value)
            };
        }
#endif

        private static void LogAdRevenueToAppsFlyer(AdImpressionData data)
        {
#if APPSFLYER_DEPENDENCIES_INSTALLED && !GAMEUP_MMP_ADJUST
            var adRevenueData = new AFAdRevenueData(
                data.AdNetwork ?? "unknown",
                GetAppsFlyerMediationNetwork(data),
                data.ResolvedCurrency,
                data.Revenue.Value);
            var adRevenueParams = new Dictionary<string, string> { [AdRevenueScheme.AD_TYPE] = data.FormatName };
            if (!string.IsNullOrEmpty(data.AdUnit)) adRevenueParams[AdRevenueScheme.AD_UNIT] = data.AdUnit;
            if (!string.IsNullOrEmpty(data.InstanceName)) adRevenueParams[AdRevenueScheme.PLACEMENT] = data.InstanceName;

            AppsFlyerUtils.LogAdRevenue(adRevenueData, adRevenueParams);
#endif
        }
    }
}
