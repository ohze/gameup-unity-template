using GameUp.Core;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameUp.SDK
{
    public abstract class BaseAdFormat : IAdFormat
    {
        protected readonly AdUnitConfig _config;
        protected readonly AdUnitType _adType;
        protected readonly string _networkName;
        
        /// <summary>Vừa gửi một request (mỗi tầng waterfall một lần).</summary>
        public event Action<string> OnAdRequested;
        public event Action<string> OnAdLoaded;
        public event Action<string, string> OnAdLoadFailed;
        public event Action<string> OnAdDisplayed;
        public event Action<string, string> OnAdDisplayFailed;
        public event Action<string> OnAdClosed;
        
        protected void NotifyAdDisplayed(string where) => RaiseSafely(() => OnAdDisplayed?.Invoke(where), nameof(OnAdDisplayed), where);
        protected void NotifyAdDisplayFailed(string where, string error) =>
            RaiseSafely(() => OnAdDisplayFailed?.Invoke(where, error), nameof(OnAdDisplayFailed), where);

        protected void NotifyAdClosed(string where) => RaiseSafely(() => OnAdClosed?.Invoke(where), nameof(OnAdClosed), where);

        /// <summary>
        /// Không ném: listener (analytics, code game) lỗi không được chặn request quảng cáo, kẹt cờ đang-load,
        /// hay chặn phần trả kết quả show (onSuccess/onFail) chạy sau nó.
        /// </summary>
        private void RaiseSafely(Action raise, string eventName, string where)
        {
            try
            {
                raise();
            }
            catch (Exception e)
            {
                GULogger.Exception(e, $"GameUp.Ads {eventName} | {_adType} | where={where}");
            }
        }

        /// <summary>Giải phóng ad native mà không ném, để lỗi Destroy không chặn onSuccess/onFail.</summary>
        protected void ReleaseSafely(Action destroy, string where)
        {
            try
            {
                destroy();
            }
            catch (Exception e)
            {
                GULogger.Exception(e, $"GameUp.Ads Release | {_adType} | where={where}");
            }
        }

        
        private readonly Dictionary<string, bool> _isLoadingByUnitId = new Dictionary<string, bool>();
        private readonly Dictionary<string, EcpmFloor> _floorByUnitId = new Dictionary<string, EcpmFloor>();
        private readonly Dictionary<string, string> _shownWhereByUnitId = new Dictionary<string, string>();

        /// <summary>Số lượt waterfall thất bại LIÊN TIẾP của mỗi placement. Đếm theo placement chứ không
        /// theo unitId vì backoff chỉ áp dụng khi đã rơi hết mọi tầng.</summary>
        private readonly Dictionary<string, int> _waterfallAttemptsByWhere = new Dictionary<string, int>();

        protected const int LoadRetryExponentCap = 6;

        protected BaseAdFormat() { }
        
        protected BaseAdFormat(AdUnitConfig config, AdUnitType adType, string networkName)
        {
            _config = config;
            _adType = adType;
            _networkName = networkName;
        }

        /// <summary>
        /// Bắt đầu waterfall: chỉ request tầng CAO NHẤT có ID hợp lệ. No-fill mới rơi xuống tầng dưới
        /// (xem <see cref="HandleLoadFailed"/>).
        ///
        /// Trước đây hàm này bắn cả 3 tầng cùng lúc: 3 request cho 1 impression, 2 ad thừa nằm chờ hết
        /// hạn. AdMob theo dõi match rate và show rate nên tỉ lệ thấp kéo eCPM và ưu tiên phân phối xuống.
        /// </summary>
        public virtual void Load(string where = null)
        {
            var floors = _config.GetActiveFloors();

            // Placement này đang có tầng nào bay dở thì để yên. Không có chốt này, gọi Load() lúc
            // waterfall đang ở tầng giữa (vd Show không sẵn ad nên gọi Load) sẽ mở thêm một request
            // ở tầng cao chạy song song — đúng thứ vừa bỏ đi.
            for (int i = 0; i < floors.Length; i++)
            {
                string id = _config.ResolveUnitId(_adType, where, floors[i]);
                if (!string.IsNullOrEmpty(id) && _isLoadingByUnitId.TryGetValue(id, out bool loading) && loading) return;
            }

            for (int i = 0; i < floors.Length; i++)
            {
                // Bỏ qua tầng chưa điền ID: nếu cứ gọi LoadByFloor thì nó return sớm, không có callback
                // fail nào bắn ra và waterfall đứng im vĩnh viễn.
                if (string.IsNullOrEmpty(_config.ResolveUnitId(_adType, where, floors[i]))) continue;

                LoadByFloor(where, floors[i]);
                return;
            }
        }

        public void LoadByFloor(string where, EcpmFloor floor)
        {
            string unitId = _config.ResolveUnitId(_adType, where, floor);
            if (string.IsNullOrEmpty(unitId)) return;

            if (_isLoadingByUnitId.TryGetValue(unitId, out bool loading) && loading)
            {
                return;
            }

            _isLoadingByUnitId[unitId] = true;
            _floorByUnitId[unitId] = floor;
            LogTrace($"request_{floor}", unitId, where);
            RaiseSafely(() => OnAdRequested?.Invoke(where), nameof(OnAdRequested), where);
            
            RequestAdInternal(unitId, where, floor);
        }

        public void LoadAll()
        {
            if (_config == null) return;
            var placements = _config.GetAllPlacements();
            foreach (var placement in placements)
            {
                Load(placement);
            }
        }

        public abstract bool IsAvailable(string where = null);

        protected abstract void RequestAdInternal(string unitId, string where, EcpmFloor floor);

        protected void HandleLoadFailed(string unitId, string where, EcpmFloor floor, string error)
        {
            _isLoadingByUnitId[unitId] = false;
            RaiseSafely(() => OnAdLoadFailed?.Invoke(where, error), nameof(OnAdLoadFailed), where);

            // Bước RƠI TẦNG của waterfall: còn tầng thấp hơn thì thử ngay, không chờ backoff.
            var floors = _config.GetActiveFloors();
            int index = Array.IndexOf(floors, floor);
            if (index >= 0)
            {
                for (int i = index + 1; i < floors.Length; i++)
                {
                    string nextUnitId = _config.ResolveUnitId(_adType, where, floors[i]);
                    // Bỏ qua tầng trống hoặc trùng ID với tầng vừa lỗi: cả hai đều làm LoadByFloor
                    // return sớm (ID rỗng, hoặc dính cờ đang-load) và waterfall đứng im.
                    if (string.IsNullOrEmpty(nextUnitId) || nextUnitId == unitId) continue;

                    LogTrace($"load_failed_fallthrough_{floor}", unitId, where, $"next={floors[i]}, error={error}");
                    LoadByFloor(where, floors[i]);
                    return;
                }
            }

            // Đã rơi hết tầng → backoff rồi chạy lại waterfall từ đầu.
            string key = WaterfallKey(where);
            int attempts = (_waterfallAttemptsByWhere.TryGetValue(key, out int a) ? a : 0) + 1;
            _waterfallAttemptsByWhere[key] = attempts;

            float retryDelay = (float)Math.Pow(2, Math.Min(LoadRetryExponentCap, attempts));
            LogTrace($"load_failed_retry_{floor}", unitId, where, $"delay={retryDelay}s, attempt={attempts}, error={error}");
            MainThreadDispatcher.Enqueue(() =>
            {
                // Gọi Load() (virtual) chứ không phải floors[0]: banner và native banner override Load
                // để khoá riêng tầng All, restart bằng floors[0] sẽ kéo chúng lên tầng High không có ID.
                TimerHelper.Schedule(retryDelay, () => Load(where));
            });
        }

        protected void HandleLoadSuccess(string unitId, string where)
        {
            _isLoadingByUnitId[unitId] = false;
            _waterfallAttemptsByWhere[WaterfallKey(where)] = 0;
            RaiseSafely(() => OnAdLoaded?.Invoke(where), nameof(OnAdLoaded), where);
            LogTrace("load_success", unitId, where);
        }

        private static string WaterfallKey(string where) => string.IsNullOrEmpty(where) ? "default" : where;
        
        protected void LogTrace(string phase, string unitId, string where, string extra = null)
        {
            var msg = $"[GameUp] {_adType} {phase} | where={where ?? "null"} | unitId={unitId ?? "null"}";
            if (!string.IsNullOrEmpty(extra)) msg += $" | {extra}";
            GULogger.Log(msg);
        }
        
        /// <summary>
        /// Gọi ngay trước khi show. Một ad unit phục vụ nhiều placement và thường preload bằng "default", nên doanh thu
        /// phải tính cho nơi ad được hiển thị chứ không phải nơi nó được load.
        /// </summary>
        protected void MarkShown(string unitId, string where) => _shownWhereByUnitId[unitId] = where;

        /// <param name="placement">Placement lúc load; chỉ dùng khi unit chưa từng qua <see cref="MarkShown"/>.</param>
        /// <param name="debugAdSource">Ad source thật, chỉ để hiển thị debug (xem <see cref="AdImpressionData.DebugAdSource"/>).</param>
        /// <param name="adNetwork">Mạng thực sự phục vụ ad nếu SDK mediation cho biết (vd MAX AdInfo.NetworkName); null = tên mediation.</param>
        protected void TrackRevenue(string adUnitId, string placement, string adFormat, double revenue,
            string currency = null, string adNetwork = null, string debugAdSource = null)
        {
            var data = new AdImpressionData
            {
                AdNetwork = string.IsNullOrEmpty(adNetwork) ? _networkName : adNetwork,
                Mediation = ToMediation(_networkName),
                DebugAdSource = debugAdSource,
                AdUnit = adUnitId,
                InstanceName = adUnitId != null && _shownWhereByUnitId.TryGetValue(adUnitId, out string shownWhere) ? shownWhere : placement,
                AdFormat = adFormat,
                Revenue = revenue,
                Currency = currency
            };
            MainThreadDispatcher.Enqueue(() => AdsEvent.RaiseImpressionDataReady(data));
        }

        private static MediationProvider ToMediation(string networkName)
        {
            return networkName switch
            {
                "Admob" => MediationProvider.Admob,
                "MAX" => MediationProvider.Max,
                "LevelPlay" => MediationProvider.IronSource,
                _ => MediationProvider.None,
            };
        }

        protected string WhereByKey(string key) => _config.WhereByKey(_adType, key);

        /// <summary>Tầng eCPM đã dùng khi request unit này. Cho phép handler đăng ký một lần
        /// (không cần closure theo từng lần load) mà vẫn gắn đúng nhãn floor cho revenue.</summary>
        protected EcpmFloor FloorOf(string unitId) =>
            unitId != null && _floorByUnitId.TryGetValue(unitId, out var floor) ? floor : EcpmFloor.All;
    }
}