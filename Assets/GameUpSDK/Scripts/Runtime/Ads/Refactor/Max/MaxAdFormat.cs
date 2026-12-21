#if MAXSDK_DEPENDENCIES_INSTALLED
using System;
using System.Collections.Generic;

namespace GameUp.SDK
{
    /// <summary>
    /// Phần chung của Interstitial / Rewarded / App Open trên AppLovin MAX.
    ///
    /// Event của MAX là static và dùng chung cho mọi ad unit, nên lớp con đăng ký MỘT lần trong constructor và
    /// tra ngược context theo ad unit id. Trước đây mỗi lần load/show lại += một bộ closure: nhiều placement load
    /// cùng lúc là chạm ngưỡng cảnh báo rò subscriber của MAX, và handler rò lại mỗi khi thiếu một callback.
    ///
    /// Mọi callback chạy trên main thread (<see cref="MaxNetwork"/> bật InvokeEventsOnUnityMainThread trước khi init).
    /// </summary>
    public abstract class MaxAdFormat : BaseAdFormat, IDisposable
    {
        private readonly struct LoadRequest
        {
            public readonly string Where;
            public readonly EcpmFloor Floor;

            public LoadRequest(string where, EcpmFloor floor)
            {
                Where = where;
                Floor = floor;
            }
        }

        private readonly struct ShowRequest
        {
            public readonly string Where;
            public readonly Action OnClosed;
            public readonly Action OnDisplayFailed;

            public ShowRequest(string where, Action onClosed, Action onDisplayFailed)
            {
                Where = where;
                OnClosed = onClosed;
                OnDisplayFailed = onDisplayFailed;
            }
        }

        private readonly Dictionary<string, LoadRequest> _loads = new Dictionary<string, LoadRequest>();
        private readonly Dictionary<string, ShowRequest> _shows = new Dictionary<string, ShowRequest>();

        protected MaxAdFormat(AdUnitConfig config, AdUnitType adType) : base(config, adType, "MAX") { }

        /// <summary>Gỡ handler khỏi event static của MAX.</summary>
        public abstract void Dispose();

        protected abstract bool IsUnitReady(string unitId);
        protected abstract void LoadUnit(string unitId);
        protected abstract void ShowUnit(string unitId, string where);

        public override bool IsAvailable(string where = null) => FindReadyUnit(where) != null;

        public virtual void Show(string where, Action onSuccess, Action onFail)
        {
            string unitId = FindReadyUnit(where);
            if (unitId == null)
            {
                NotifyAdDisplayFailed(where, "not_ready");
                Load(where);
                onFail?.Invoke();
                return;
            }

            ShowReadyUnit(unitId, where, onSuccess, onFail);
        }

        /// <summary>Unit sẵn sàng ở tầng eCPM cao nhất, null nếu chưa tầng nào có ad.</summary>
        protected string FindReadyUnit(string where)
        {
            foreach (var floor in _config.GetActiveFloors())
            {
                string unitId = _config.ResolveUnitId(_adType, where, floor);
                if (!string.IsNullOrEmpty(unitId) && IsUnitReady(unitId)) return unitId;
            }
            return null;
        }

        protected void ShowReadyUnit(string unitId, string where, Action onClosed, Action onDisplayFailed)
        {
            _shows[unitId] = new ShowRequest(where, onClosed, onDisplayFailed);

            // MAX ghi rõ trong MaxSdkCallbacks: OnAdDisplayedEvent "may not be received by Unity until the ad closes"
            // → không dùng được để ẩn banner/pause capping đúng lúc. Báo displayed ngay trước khi show, và bù bằng
            // HandleDisplayFailed khi MAX không present được.
            NotifyAdDisplayed(where);
            ShowUnit(unitId, where);
        }

        protected override void RequestAdInternal(string unitId, string where, EcpmFloor floor)
        {
            _loads[unitId] = new LoadRequest(where, floor);
            LoadUnit(unitId);
        }

        protected void HandleLoaded(string unitId, MaxSdkBase.AdInfo info)
        {
            if (!_loads.Remove(unitId, out var request)) return;
            HandleLoadSuccess(unitId, request.Where);
        }

        protected void HandleLoadFailed(string unitId, MaxSdkBase.ErrorInfo error)
        {
            if (!_loads.Remove(unitId, out var request)) return;
            HandleLoadFailed(unitId, request.Where, request.Floor, $"{error.Code}: {error.Message}");
        }

        protected void HandleHidden(string unitId, MaxSdkBase.AdInfo info)
        {
            if (!_shows.Remove(unitId, out var request)) return;
            NotifyAdClosed(request.Where);
            // Load trước khi trả kết quả: callback của game ném lỗi cũng không làm mất lượt nạp ad kế tiếp.
            Load(request.Where);
            MainThreadDispatcher.Enqueue(request.OnClosed);
        }

        /// <summary>Thiếu nhánh này thì khi MAX không present được, onSuccess/onFail không bao giờ chạy và game treo ở màn chờ.</summary>
        protected void HandleDisplayFailed(string unitId, MaxSdkBase.ErrorInfo error, MaxSdkBase.AdInfo info)
        {
            if (!_shows.Remove(unitId, out var request)) return;
            NotifyAdDisplayFailed(request.Where, $"{error.Code}: {error.Message}");
            Load(request.Where);
            MainThreadDispatcher.Enqueue(request.OnDisplayFailed);
        }

        /// <summary>
        /// Placement gửi lên analytics / MMP là "where" của game (MAX trả lại đúng chuỗi truyền vào lúc show), không phải
        /// NetworkPlacement — đó là ID nội bộ của từng ad network, không nhóm báo cáo theo vị trí được.
        /// </summary>
        protected void TrackMaxRevenue(string unitId, MaxSdkBase.AdInfo info, string adFormat)
        {
            string where = string.IsNullOrEmpty(info.Placement) ? WhereByKey(unitId) : info.Placement;
            TrackRevenue(unitId, where, adFormat, info.Revenue, adNetwork: info.NetworkName);
        }
    }
}
#endif
