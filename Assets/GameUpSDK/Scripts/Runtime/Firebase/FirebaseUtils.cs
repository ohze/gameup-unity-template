using System;
using UnityEngine;
using System.Collections.Generic;
using GameUp.Core;
#if FIREBASE_DEPENDENCIES_INSTALLED
using Firebase;
using Firebase.Analytics;
using Firebase.Crashlytics;
using Firebase.Extensions;
#endif

namespace GameUp.SDK
{
    public class FirebaseUtils : MonoSingleton<FirebaseUtils>
    {
        private const int MaxPendingLogs = 500;

        private bool _initialized;
        public Action<bool> onInitialized;
        /// <summary>True khi Firebase đã init xong (dùng để RemoteConfig init sau).</summary>
        public new bool IsInitialized => _initialized;

#if FIREBASE_DEPENDENCIES_INSTALLED
        /// <summary>Log phát sinh trước khi Firebase init xong (app open lúc cold start, event đầu phiên).</summary>
        private readonly PendingActionQueue _pendingLogs = new PendingActionQueue(MaxPendingLogs);

        /// <summary>Init thất bại hẳn: phiên này không gửi được gì nữa, không giữ log làm gì.</summary>
        private bool _hasInitFailed;

        protected override void Awake()
        {
            base.Awake();
            FirebaseInit();
        }

        private void FirebaseInit()
        {
            if (!IsEditor())
            {
                FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
                {
                    if (task.IsCanceled || task.IsFaulted)
                    {
                        HandleInitFailed(task.Exception?.Message ?? "Unknown");
                        return;
                    }

                    var dependencyStatus = task.Result;
                    if (dependencyStatus == DependencyStatus.Available)
                    {
                        Initialized();
                    }
                    else
                    {
                        HandleInitFailed($"Could not resolve dependencies: {dependencyStatus}");
                    }
                });
            }
            else
            {
                _initialized = true;
                onInitialized?.Invoke(true);
            }
        }

        private void Initialized()
        {
            // CheckAndFixDependencies chỉ soát Google Play services: thiếu / sai google-services.json thì tới đây Firebase mới ném lỗi.
            // Đánh dấu sẵn sàng trước đó là mọi event sau này đều ném theo và chặn luôn việc load ads.
            try
            {
                FirebaseAnalytics.SetAnalyticsCollectionEnabled(true);
                Crashlytics.IsCrashlyticsCollectionEnabled = true;
            }
            catch (Exception e)
            {
                HandleInitFailed(e.Message);
                return;
            }

            _initialized = true;
            _pendingLogs.Flush();
            onInitialized?.Invoke(true);
        }

        private void HandleInitFailed(string error)
        {
            _hasInitFailed = true;
            GULogger.Error("GameUp", $"[Firebase] Init failed: {error} — bỏ {_pendingLogs.Count} log đang chờ, phiên này không có analytics.");
            _pendingLogs.Clear();
            onInitialized?.Invoke(false);
        }

        private static bool IsEditor() => Application.isEditor;

        /// <summary>Chạy ngay nếu Firebase đã sẵn sàng, chưa thì giữ lại tới lúc init xong. Gọi trên main thread.</summary>
        public static void RunWhenReady(Action action) => Instance.RunOrQueue(action);

        private void RunOrQueue(Action action)
        {
            if (_initialized)
            {
                action();
                return;
            }
            if (!_hasInitFailed) _pendingLogs.TryEnqueue(action);
        }

        public static void LogEventsAPI(string eventId, Dictionary<object, object> param = null)
        {
            Instance._LogEvents(eventId, param);
        }

        /// <summary>
        /// Logs a single-parameter event. Pass null or empty paramName/paramValue for no params.
        /// </summary>
        public static void LogEvent(string eventName, string paramName, string paramValue)
        {
            if (string.IsNullOrEmpty(paramName) || paramValue == null)
            {
                Instance._LogEvents(eventName, null);
                return;
            }
            var param = new Dictionary<object, object> { { paramName, paramValue } };
            Instance._LogEvents(eventName, param);
        }

        public static void LogEvent(string eventName, Parameter[] parameters)
        {
            Instance._LogEventWithParameters(eventName, parameters);
        }

        private void _LogEventWithParameters(string eventId, Parameter[] parameters)
        {
            if (!_initialized)
            {
                RunOrQueue(() => _LogEventWithParameters(eventId, parameters));
                return;
            }
            if (IsEditor())
            {
                Debug.Log("[Firebase] " + eventId);
                return;
            }
            if (parameters == null || parameters.Length == 0)
                FirebaseAnalytics.LogEvent(eventId);
            else
                FirebaseAnalytics.LogEvent(eventId, parameters);
        }

        #region Log Events

        private void _LogEvents(string eventId, Dictionary<object, object> param = null)
        {
            if (!_initialized)
            {
                // Chép lại: AdsTracker dùng chung một dictionary cho mọi event.
                var snapshot = param == null ? null : new Dictionary<object, object>(param);
                RunOrQueue(() => _LogEvents(eventId, snapshot));
                return;
            }
            if (IsEditor())
            {
                Debug.Log("[Firebase] " + eventId);
                return;
            }

            if (param == null)
            {
                FirebaseAnalytics.LogEvent(eventId.ToString());
            }
            else
            {
                var parameters = new List<Parameter>();
                foreach (var p in param)
                {
                    if (p.Value != null)
                        parameters.Add(new Parameter(p.Key.ToString(), p.Value.ToString()));
                }
                FirebaseAnalytics.LogEvent(eventId.ToString(), parameters.ToArray());
            }
        }

        public void LogError(string error)
        {
            if (!_initialized) return;
            if (IsEditor()) { Debug.Log("[Firebase] " + error); return; }
            Crashlytics.Log(error);
        }

        public void LogException(Exception e)
        {
            if (!_initialized) return;
            if (IsEditor()) { Debug.Log("[Firebase] " + e.Message); return; }
            Crashlytics.LogException(e);
        }

        #endregion
#else
        protected override void Awake()
        {
            base.Awake();
            _initialized = true;
            onInitialized?.Invoke(true);
        }

        public static void LogEventsAPI(string eventId, Dictionary<object, object> param = null) { }
        public static void LogEvent(string eventName, string paramName, string paramValue) { }
        public void LogError(string error) { }
        public void LogException(Exception e) { }
#endif
    }
}
