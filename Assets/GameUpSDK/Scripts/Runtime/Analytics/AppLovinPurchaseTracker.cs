using System;
using System.Collections.Generic;
using System.Globalization;
#if MAXSDK_DEPENDENCIES_INSTALLED
using GameUp.Core;
#endif
using UnityEngine;

namespace GameUp.SDK
{
    /// <summary>
    /// Gửi lượt mua thẳng cho AppLovin (event "iap" của SDK) để tối ưu campaign AppLovin khi project KHÔNG chuyển IAP qua MMP.
    /// Tắt mặc định: MMP đã chuyển event mua mà bật thêm ở đây là AppLovin tính đôi doanh thu.
    /// </summary>
    public static class AppLovinPurchaseTracker
    {
        // Tên event / tham số theo AppLovinEventTypes và AppLovinEventParameters của native SDK.
        public const string EventPurchase = "iap";
        public const string ParamAmount = "amount";
        public const string ParamCurrency = "currency";
        public const string ParamSku = "sku";
        public const string ParamTransactionId = "store_id";
        public const string ParamReceiptData = "receipt_data";
        public const string ParamReceiptSignature = "receipt_data_signature";

        [Serializable]
        private class UnityReceipt
        {
            public string Payload;
        }

        [Serializable]
        private class GooglePayload
        {
            public string json;
            public string signature;
        }

        public static void Track(double revenue, string currency, string productId, string orderId, string unityReceipt)
        {
#if MAXSDK_DEPENDENCIES_INSTALLED
            var config = GameUpAdsConfig.Instance;
            if (config == null || !config.max.trackPurchasesToAppLovin || revenue <= 0d) return;
            if (!MaxSdk.IsInitialized())
            {
                GULogger.Warning("GameUp", $"Bỏ qua IAP → AppLovin '{productId}': MAX chưa init.");
                return;
            }

            bool isAndroid = Application.platform == RuntimePlatform.Android;
            MaxSdk.TrackEvent(EventPurchase, BuildParameters(revenue, currency, productId, orderId, unityReceipt, isAndroid));
#endif
        }

        /// <summary>
        /// Android kèm dữ liệu + chữ ký Google Play để AppLovin xác thực (cần Google Public Key trên dashboard);
        /// iOS xác thực bằng transaction id.
        /// </summary>
        public static Dictionary<string, string> BuildParameters(double revenue, string currency, string productId, string orderId,
            string unityReceipt, bool isAndroid)
        {
            var parameters = new Dictionary<string, string>
            {
                [ParamAmount] = revenue.ToString(CultureInfo.InvariantCulture),
                [ParamCurrency] = currency ?? string.Empty,
                [ParamSku] = productId ?? string.Empty
            };
            if (!isAndroid)
            {
                parameters[ParamTransactionId] = orderId ?? string.Empty;
                return parameters;
            }

            var payload = ParseGooglePayload(unityReceipt);
            if (payload == null) return parameters;
            parameters[ParamReceiptData] = payload.json;
            parameters[ParamReceiptSignature] = payload.signature;
            return parameters;
        }

        private static GooglePayload ParseGooglePayload(string unityReceipt)
        {
            if (string.IsNullOrWhiteSpace(unityReceipt)) return null;
            try
            {
                string rawPayload = JsonUtility.FromJson<UnityReceipt>(unityReceipt)?.Payload;
                var payload = string.IsNullOrEmpty(rawPayload) ? null : JsonUtility.FromJson<GooglePayload>(rawPayload);
                return string.IsNullOrEmpty(payload?.json) || string.IsNullOrEmpty(payload.signature) ? null : payload;
            }
            catch (ArgumentException)
            {
                // Fake store / store khác: receipt không phải JSON của Google Play.
                return null;
            }
        }
    }
}
