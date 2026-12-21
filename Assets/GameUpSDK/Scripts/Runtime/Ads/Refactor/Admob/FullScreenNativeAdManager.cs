using GameUp.Core;
using UnityEngine;
using System;
using System.Runtime.InteropServices;
using UnityEngine.Scripting; // Bắt buộc cho [Preserve]

namespace GameUp.SDK
{
    public class FullScreenNativeAdManager : MonoSingleton<FullScreenNativeAdManager>
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaClass bridgeClass;
        private AndroidJavaObject currentActivity;
#endif

        // Chặn show chồng: gọi show 2 lần liền từng làm Java remove ra ad null → NPE (Crashlytics
        // UnityNativeFullScreen.java renderFullScreenAd). Java luôn bắn onAdClosed sau mỗi lần showAd
        // (kể cả khi bỏ qua vì ad null / activity destroyed) nên cờ này luôn được reset.
        // iOS cũng cần: showAd chồng sẽ gỡ ad cũ mà không báo closed → mất onSuccess của lần show trước.
        private bool _isShowing;
        private bool _initialized;

        // Lưu vết vị trí và ID đang hiển thị trên màn hình
        private string _currentShowingUnitId;
        private string _currentShowingWhere;

        // Các event giờ đây mang theo tham số unitId (và where) để phân biệt quảng cáo
        public event Action<string> OnAdLoadedEvent;
        public event Action<string, string> OnAdLoadFailedEvent;
        public event Action<string, string> OnAdClosedEvent;
        public event Action<string, string> OnAdDisplayedEvent;
        /// <summary>unitId, where, giá trị (đơn vị tiền tệ, không phải micros), mã tiền tệ ISO 4217.</summary>
        public event Action<string, string, double, string> OnAdPaidEvent;
        public event Action<string, string> OnAdLogEvent; // Sự kiện Log mở rộng nếu cần dùng ở UI

#if UNITY_IOS && !UNITY_EDITOR
        public delegate void NativeAdLoadedDelegate(string unitId);
        public delegate void NativeAdFailedDelegate(string unitId, string error);
        public delegate void NativeAdClosedDelegate(string unitId);
        public delegate void NativeAdPaidDelegate(string unitId, double value, string currency);
        public delegate void NativeAdLogDelegate(string unitId, string message);

        [DllImport("__Internal")]
        private static extern void _iosLoadNativeAd(string adUnitId, NativeAdLoadedDelegate onLoaded, NativeAdFailedDelegate onFailed, NativeAdClosedDelegate onClosed, NativeAdPaidDelegate onPaid, NativeAdLogDelegate onLog);

        [DllImport("__Internal")]
        [return: MarshalAs(UnmanagedType.I1)]
        private static extern bool _iosIsNativeAdReady(string adUnitId);

        [DllImport("__Internal")]
        private static extern void _iosShowNativeAd(string adUnitId);

        [DllImport("__Internal")]
        private static extern void _iosHideNativeAd();

        [AOT.MonoPInvokeCallback(typeof(NativeAdLoadedDelegate))]
        private static void OnIosAdLoaded(string unitId) { if (Instance != null) Instance.HandleAdLoaded(unitId); }

        [AOT.MonoPInvokeCallback(typeof(NativeAdFailedDelegate))]
        private static void OnIosAdFailed(string unitId, string error) { if (Instance != null) Instance.HandleAdFailedToLoad(unitId, error); }

        [AOT.MonoPInvokeCallback(typeof(NativeAdClosedDelegate))]
        private static void OnIosAdClosed(string unitId) { if (Instance != null) Instance.HandleAdClosed(unitId); }

        [AOT.MonoPInvokeCallback(typeof(NativeAdPaidDelegate))]
        private static void OnIosAdPaid(string unitId, double value, string currency) { if (Instance != null) Instance.HandleAdPaid(unitId, value, currency); }

        [AOT.MonoPInvokeCallback(typeof(NativeAdLogDelegate))]
        private static void OnIosAdLog(string unitId, string message) { if (Instance != null) Instance.HandleAdLog(unitId, message); }
#endif

#if UNITY_ANDROID && !UNITY_EDITOR
        [Preserve]
        private class NativeAdCallbackProxy : AndroidJavaProxy
        {
            private readonly FullScreenNativeAdManager _manager;
            private readonly string _unitId;

            // Proxy nay lưu trữ UnitId để gọi ngược về đúng ID
            public NativeAdCallbackProxy(FullScreenNativeAdManager manager, string unitId)
                : base("com.plugins.nativebridge.UnityNativeFullScreen$INativeAdCallback")
            {
                _manager = manager;
                _unitId = unitId;
            }

            [Preserve] public void onAdLoaded() => _manager.HandleAdLoaded(_unitId);
            [Preserve] public void onAdFailedToLoad(string error) => _manager.HandleAdFailedToLoad(_unitId, error);
            [Preserve] public void onAdClosed() => _manager.HandleAdClosed(_unitId);
            [Preserve] public void onAdPaid(double value, string currency) => _manager.HandleAdPaid(_unitId, value, currency);
            [Preserve] public void onLog(string message) => _manager.HandleAdLog(_unitId, message);
        }
#endif

        protected override void Awake()
        {
            base.Awake();
            DontDestroyOnLoad(gameObject);
        }

        public void RequestAd(string adUnit)
        {
            if (!_initialized)
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                currentActivity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                bridgeClass = new AndroidJavaClass("com.plugins.nativebridge.UnityNativeFullScreen");
#endif
                _initialized = true;
            }

#if UNITY_ANDROID && !UNITY_EDITOR
            if (bridgeClass != null && currentActivity != null)
            {
                var proxy = new NativeAdCallbackProxy(this, adUnit);
                bridgeClass.CallStatic("loadAd", currentActivity, adUnit, proxy);
            }
#elif UNITY_IOS && !UNITY_EDITOR
            _iosLoadNativeAd(adUnit, OnIosAdLoaded, OnIosAdFailed, OnIosAdClosed, OnIosAdPaid, OnIosAdLog);
#endif
        }

        public bool IsAdReady(string adUnit)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (bridgeClass != null) return bridgeClass.CallStatic<bool>("isAdLoaded", adUnit);
#elif UNITY_IOS && !UNITY_EDITOR
            return _iosIsNativeAdReady(adUnit);
#endif
#if !UNITY_IOS || UNITY_EDITOR
            return false;
#endif
        }

        /// <returns>true nếu đã đẩy lệnh show xuống native — khi đó <see cref="OnAdClosedEvent"/> chắc chắn sẽ bắn.</returns>
        public bool ShowFullScreenAd(string adUnit, string where)
        {
            if (_isShowing)
            {
                GULogger.Warning("GameUp-FullScreenNative", $"ShowFullScreenAd bỏ qua ({where}): đang có native full-screen hiển thị.");
                return false;
            }

            if (!IsAdReady(adUnit))
            {
                RequestAd(adUnit);
                return false;
            }

            _isShowing = true;
            _currentShowingUnitId = adUnit;
            _currentShowingWhere = where;
            HandleAdDisplayed(adUnit, where);

#if UNITY_ANDROID && !UNITY_EDITOR
            bridgeClass.CallStatic("showAd", currentActivity, adUnit);
#elif UNITY_IOS && !UNITY_EDITOR
            _iosShowNativeAd(adUnit);
#endif
            return true;
        }

        public void ForceCloseAd()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (bridgeClass != null && currentActivity != null) bridgeClass.CallStatic("hideAd", currentActivity);
#elif UNITY_IOS && !UNITY_EDITOR
            _iosHideNativeAd();
#endif
        }

        internal void HandleAdLoaded(string unitId) => MainThreadDispatcher.Enqueue(() => OnAdLoadedEvent?.Invoke(unitId));
        internal void HandleAdFailedToLoad(string unitId, string error) => MainThreadDispatcher.Enqueue(() => OnAdLoadFailedEvent?.Invoke(unitId, error));
        internal void HandleAdDisplayed(string unitId, string where) => MainThreadDispatcher.Enqueue(() => OnAdDisplayedEvent?.Invoke(unitId, where));
        internal void HandleAdClosed(string unitId) => MainThreadDispatcher.Enqueue(() =>
        {
            _isShowing = false;
            OnAdClosedEvent?.Invoke(unitId, _currentShowingWhere);
        });
        internal void HandleAdPaid(string unitId, double value, string currency) =>
            MainThreadDispatcher.Enqueue(() => OnAdPaidEvent?.Invoke(unitId, _currentShowingWhere, value, currency));

        internal void HandleAdLog(string unitId, string message) => MainThreadDispatcher.Enqueue(() => {
            GULogger.Verbose("FullScreenNative", $"({unitId}) {message}");
            OnAdLogEvent?.Invoke(unitId, message);
        });
    }
}
