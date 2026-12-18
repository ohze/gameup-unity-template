// Android device: UMP chạy qua bridge Java GameUpConsent (không AndroidJavaProxy → không ANR nativeProxyInvoke).
// iOS / Editor: giữ plugin UMP C# của GMA (iOS callback qua P/Invoke, không có vấn đề attach thread Java).
#if ADMOB_DEPENDENCIES_INSTALLED && UNITY_ANDROID && !UNITY_EDITOR
#define GAMEUP_UMP_JAVA
#elif ADMOB_DEPENDENCIES_INSTALLED && (UNITY_ANDROID || UNITY_IOS)
#define GAMEUP_UMP_PLUGIN
#endif
using System;
using System.Collections;
using UnityEngine;
using GameUp.Core;
#if GAMEUP_UMP_PLUGIN
using System.Collections.Generic;
using GoogleMobileAds.Ump.Api;
#endif
#if UNITY_IOS
using Unity.Advertisement.IosSupport;
#endif

namespace GameUp.SDK
{
    /// <summary>
    /// Kết quả luồng privacy. Hai tín hiệu này ĐỘC LẬP với nhau, đừng gộp làm một:
    /// một bên quyết định có được bắn request hay không, bên kia chỉ ảnh hưởng chất lượng ad.
    /// </summary>
    public readonly struct PrivacyResult
    {
        /// <summary>
        /// Có được phép bắn ad request không (UMP <c>CanRequestAds</c>).
        /// false = KHÔNG request ở bất kỳ mạng nào — chuỗi TCF do UMP ghi ra cũng ràng buộc
        /// MAX/LevelPlay, nên đẩy sang mạng khác không làm request hợp lệ hơn.
        /// Trường hợp này HIẾM: user từ chối personalized ads vẫn cho true.
        /// </summary>
        public readonly bool CanRequestAds;

        /// <summary>
        /// Được phép dùng định danh cho quảng cáo cá nhân hoá / attribution (ATT trên iOS + UMP).
        /// false chỉ làm ad rơi về non-personalized (eCPM thấp hơn) — KHÔNG phải lý do chặn ads.
        /// </summary>
        public readonly bool TrackingAllowed;

        public PrivacyResult(bool canRequestAds, bool trackingAllowed)
        {
            CanRequestAds = canRequestAds;
            TrackingAllowed = trackingAllowed;
        }
    }

    /// <summary>
    /// Luồng privacy: ATT (iOS 14.5+) rồi tới UMP consent form.
    /// ATT và GDPR là hai thứ độc lập — từ chối ATT KHÔNG miễn nghĩa vụ hiện form GDPR,
    /// nên UMP luôn được chạy bất kể kết quả ATT.
    /// </summary>
    public class PrivacyManager : MonoSingleton<PrivacyManager>
    {
        private bool _started;
        private bool _completed;
        private bool _canRequestAds = true;
        private bool _attAuthorized = true; // Android/Editor không có ATT → coi như cho phép
        private Action<PrivacyResult> _onCompleted;

#if GAMEUP_UMP_JAVA
        private const string JavaBridgeClass = "com.gameup.ads.GameUpConsent";

        /// <summary>Tên cố định để UnitySendMessage tìm đúng object (GameObject.Find theo tên).</summary>
        private const string ReceiverName = "GameUpPrivacyManager";

        private AndroidJavaClass _bridge;
        private AndroidJavaObject _activity;
        private bool _umpDone;
        private Action<string> _privacyOptionsOnError;
#endif

        public bool IsCompleted => _completed;

        /// <summary>Xem <see cref="PrivacyResult.CanRequestAds"/>.</summary>
        public bool CanRequestAds => _canRequestAds;

        /// <summary>Xem <see cref="PrivacyResult.TrackingAllowed"/>.</summary>
        public bool TrackingAllowed => _attAuthorized && _canRequestAds;

        [Obsolete("Cờ cũ gộp ATT + lỗi mạng + CanRequestAds làm một. Dùng CanRequestAds (cổng chặn request) hoặc TrackingAllowed (personalized ads).")]
        public bool ConsentGranted => TrackingAllowed;

        public PrivacyResult Result => new PrivacyResult(CanRequestAds, TrackingAllowed);

        protected override void Awake()
        {
            base.Awake();
            DontDestroyOnLoad(gameObject);
#if GAMEUP_UMP_JAVA
            gameObject.name = ReceiverName;
#endif
        }

        public void BeginPrivacyFlow(Action<PrivacyResult> onCompleted = null)
        {
            if (onCompleted != null)
                _onCompleted += onCompleted;

            if (_completed)
            {
                _onCompleted?.Invoke(Result);
                _onCompleted = null;
                return;
            }

            if (_started)
                return;

            _started = true;
            StartCoroutine(RunPrivacyFlowCoroutine());
        }

        private IEnumerator RunPrivacyFlowCoroutine()
        {
#if UNITY_IOS && !UNITY_EDITOR
            yield return RequestAttCoroutine();
#endif

            // Luôn chạy UMP, kể cả khi ATT bị từ chối: user EEA từ chối ATT vẫn phải được
            // thấy form GDPR. Trước đây nhánh ATT-denied thoát sớm nên form không bao giờ hiện.
            yield return RequestUmpCoroutine();

            _completed = true;

            GULogger.Log("GameUp",
                $"PrivacyManager xong. canRequestAds={_canRequestAds}, trackingAllowed={TrackingAllowed}");

            _onCompleted?.Invoke(Result);
            _onCompleted = null;
        }

#if UNITY_IOS //&& !UNITY_EDITOR
        private IEnumerator RequestAttCoroutine()
        {
            // ATT dialog ổn định hơn khi app đã active và qua được một frame.
            while (!Application.isFocused)
                yield return null;
            yield return new WaitForSeconds(0.1f);

            ATTrackingStatusBinding.AuthorizationTrackingStatus status = ATTrackingStatusBinding.GetAuthorizationTrackingStatus();
            GULogger.Log("GameUp", $"PrivacyManager ATT start: status={status}");
            if (status == ATTrackingStatusBinding.AuthorizationTrackingStatus.NOT_DETERMINED)
            {
                GULogger.Log("GameUp", $"PrivacyManager ATT start request ATT");
                ATTrackingStatusBinding.RequestAuthorizationTracking();
                
                const float timeout = 30f;
                float elapsed = 0f;
                while (elapsed < timeout)
                {
                    yield return null;
                    elapsed += Time.unscaledDeltaTime;
                    status = ATTrackingStatusBinding.GetAuthorizationTrackingStatus();
                    if (status != ATTrackingStatusBinding.AuthorizationTrackingStatus.NOT_DETERMINED)
                    {
                        GULogger.Log("GameUp", $"PrivacyManager ATT complete: status={status}, elapsed={elapsed}");
                        break;
                    }
                }

                if (status == ATTrackingStatusBinding.AuthorizationTrackingStatus.NOT_DETERMINED)
                {
                    GULogger.Log("GameUp", $"PrivacyManager ATT Retry: status={status}");
                    ATTrackingStatusBinding.RequestAuthorizationTracking();
                }
            }

            // ATT bị từ chối = không có IDFA cho attribution/personalization.
            // KHÔNG phải lý do chặn ads: ad contextual vẫn hợp lệ và vẫn ra tiền.
            _attAuthorized = status == ATTrackingStatusBinding.AuthorizationTrackingStatus.AUTHORIZED;
            GULogger.Log("GameUp", $"PrivacyManager ATT xong. status={status}, attAuthorized={_attAuthorized}");
        }
#endif

        private IEnumerator RequestUmpCoroutine()
        {
#if GAMEUP_UMP_JAVA
            _umpDone = false;
            var admob = GameUpAdsConfig.Instance?.admob;
            bool debugEea = IsDebugEeaAllowed(admob);
            string testIds = debugEea && admob.umpTestDeviceHashedIds != null
                ? string.Join(",", admob.umpTestDeviceHashedIds)
                : string.Empty;

            try
            {
                Bridge.CallStatic("requestConsent", Activity, ReceiverName, nameof(OnUmpConsentResult), debugEea, testIds);
            }
            catch (Exception e)
            {
                // Chỉ xảy ra khi class Java không có trong build (bị strip / thiếu dependency UMP).
                // Không có bridge thì không có message nào về → thoát ngay thay vì treo luồng privacy mãi.
                GULogger.Exception(e);
                _umpDone = true;
            }

            // Java luôn gửi đúng một message (kể cả khi lỗi/exception) → không cần timeout riêng.
            // Không thể đặt timeout cứng: form đang hiện thì phải chờ user bấm.
            while (!_umpDone)
                yield return null;
#elif GAMEUP_UMP_PLUGIN
            bool done = false;

            var request = new ConsentRequestParameters();
            if (IsDebugEeaAllowed(GameUpAdsConfig.Instance?.admob))
            {
                request.ConsentDebugSettings = new ConsentDebugSettings
                {
                    DebugGeography = DebugGeography.EEA,
                    TestDeviceHashedIds = GameUpAdsConfig.Instance.admob.umpTestDeviceHashedIds ?? new List<string>()
                };
            }

            // Callback UMP về từ thread native, trong khi `done` được coroutine đọc trên main thread.
            // Ghi thẳng từ thread khác là race không có memory barrier, và LoadAndShowConsentFormIfRequired
            // lại là lệnh dựng UI — nên toàn bộ thân callback đẩy qua MainThreadDispatcher.
            ConsentInformation.Update(request, error => MainThreadDispatcher.Enqueue(() =>
            {
                if (error != null)
                {
                    // KHÔNG gán cứng canRequestAds = false ở đây. Update lỗi phần lớn là do mạng
                    // chập chờn lúc cold start, mà consent lưu từ phiên trước vẫn còn hiệu lực —
                    // vẫn phải hỏi CanRequestAds() bên dưới thay vì tự kết luận là không có consent.
                    GULogger.Warning("GameUp", $"PrivacyManager UMP update lỗi: {error.Message}");
                    done = true;
                    return;
                }

                ConsentForm.LoadAndShowConsentFormIfRequired(formError => MainThreadDispatcher.Enqueue(() =>
                {
                    if (formError != null)
                        GULogger.Warning("GameUp", $"PrivacyManager UMP form lỗi: {formError.Message}");

                    done = true;
                }));
            }));

            while (!done)
                yield return null;

            _canRequestAds = ConsentInformation.CanRequestAds();
#else
            _canRequestAds = true;
            yield break;
#endif
        }

#if GAMEUP_UMP_JAVA
        private AndroidJavaClass Bridge => _bridge ??= new AndroidJavaClass(JavaBridgeClass);

        private AndroidJavaObject Activity
        {
            get
            {
                if (_activity != null) return _activity;
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    _activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                return _activity;
            }
        }

        /// <summary>Nhận từ GameUpConsent.requestConsent qua UnitySendMessage (đã ở main thread).</summary>
        private void OnUmpConsentResult(string payload)
        {
            ParsePayload(payload, out _canRequestAds, out string error);
            if (!string.IsNullOrEmpty(error))
                GULogger.Warning("GameUp", $"PrivacyManager UMP lỗi: {error}");
            _umpDone = true;
        }

        /// <summary>Nhận từ GameUpConsent.showPrivacyOptionsForm qua UnitySendMessage.</summary>
        private void OnPrivacyOptionsResult(string payload)
        {
            ParsePayload(payload, out _canRequestAds, out string error);
            var onError = _privacyOptionsOnError;
            _privacyOptionsOnError = null;

            if (!string.IsNullOrEmpty(error))
            {
                GULogger.Warning("GameUp", $"PrivacyManager privacy options form lỗi: {error}");
                onError?.Invoke(error);
                return;
            }

            GULogger.Log("GameUp", $"PrivacyManager privacy options đóng. canRequestAds={_canRequestAds}");
        }

        /// <summary>Payload "&lt;0|1&gt;|&lt;lỗi&gt;" — xem GameUpConsent.send.</summary>
        private static void ParsePayload(string payload, out bool canRequestAds, out string error)
        {
            canRequestAds = !string.IsNullOrEmpty(payload) && payload[0] == '1';
            error = payload != null && payload.Length > 2 ? payload.Substring(2) : string.Empty;
        }
#endif

#if GAMEUP_UMP_JAVA || GAMEUP_UMP_PLUGIN
        /// <summary>
        /// Giả lập geography EEA để test consent form. Chỉ có tác dụng ở development build —
        /// bật nhầm ở bản release sẽ ép form lên toàn bộ user nên bị chặn cứng ở đây.
        /// </summary>
        private static bool IsDebugEeaAllowed(AdmobAdsSettings admob)
        {
            if (admob == null || !admob.umpDebugForceEea) return false;

            if (!Debug.isDebugBuild)
            {
                GULogger.Warning("GameUp",
                    "GameUpAdsConfig.admob.umpDebugForceEea đang bật ở bản release — đã bỏ qua. Nhớ tắt trong config.");
                return false;
            }

            GULogger.Warning("GameUp", "PrivacyManager: UMP đang chạy ở chế độ debug (ép geography = EEA).");
            return true;
        }
#endif

        /// <summary>
        /// true khi Google yêu cầu app phải có mục "Quản lý tuỳ chọn quyền riêng tư"
        /// (bắt buộc với user EEA). Dùng để quyết định hiện/ẩn nút trong Settings.
        /// </summary>
        public bool PrivacyOptionsRequired
        {
            get
            {
#if GAMEUP_UMP_JAVA
                return Bridge.CallStatic<bool>("isPrivacyOptionsRequired", Activity);
#elif GAMEUP_UMP_PLUGIN
                return ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;
#else
                return false;
#endif
            }
        }

        /// <summary>
        /// Mở lại form consent để user đổi lựa chọn. Gắn vào nút trong Settings khi
        /// <see cref="PrivacyOptionsRequired"/> là true. <paramref name="onError"/> chỉ được gọi khi lỗi.
        /// </summary>
        public void ShowPrivacyOptionsForm(Action<string> onError = null)
        {
#if GAMEUP_UMP_JAVA
            _privacyOptionsOnError = onError;
            Bridge.CallStatic("showPrivacyOptionsForm", Activity, ReceiverName, nameof(OnPrivacyOptionsResult));
#elif GAMEUP_UMP_PLUGIN
            ConsentForm.ShowPrivacyOptionsForm(formError => MainThreadDispatcher.Enqueue(() =>
            {
                if (formError != null)
                {
                    GULogger.Warning("GameUp", $"PrivacyManager privacy options form lỗi: {formError.Message}");
                    onError?.Invoke(formError.Message);
                    return;
                }

                // User có thể vừa cấp thêm consent — cập nhật lại cổng để AdsManager init được.
                _canRequestAds = ConsentInformation.CanRequestAds();
                GULogger.Log("GameUp", $"PrivacyManager privacy options đóng. canRequestAds={_canRequestAds}");
            }));
#else
            onError?.Invoke("UMP không khả dụng (thiếu AdMob dependencies).");
#endif
        }

        /// <summary>Xoá toàn bộ trạng thái consent đã lưu. CHỈ dùng để test lại form.</summary>
        public void ResetConsent()
        {
#if GAMEUP_UMP_JAVA || GAMEUP_UMP_PLUGIN
#if GAMEUP_UMP_JAVA
            Bridge.CallStatic("reset", Activity);
#elif GAMEUP_UMP_PLUGIN
            ConsentInformation.Reset();
#endif
            _completed = false;
            _started = false;
            _canRequestAds = true;
            GULogger.Warning("GameUp", "PrivacyManager: đã reset consent (chỉ dùng khi test).");
#endif
        }
    }
}
