#if MAXSDK_DEPENDENCIES_INSTALLED
using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameUp.SDK
{
    /// <summary>
    /// Banner và MREC của AppLovin MAX (BannerSize.MediumRectangle → MREC, là một API riêng bên MAX).
    ///
    /// Mỗi ad unit chỉ Create một lần; sau đó MAX tự refresh khi banner đang hiện. Plugin bỏ qua LoadBanner/LoadMRec
    /// nếu chưa tắt auto-refresh, nên nạp lại thủ công luôn là StopAutoRefresh → Load, và bật lại khi banner hiện.
    /// </summary>
    public class MaxBannerAd : BaseAdFormat, IBannerAd, IDisposable
    {
        private const string DefaultWhere = "default";

        private class AdView
        {
            public string UnitId;
            public bool IsMRec;
            public bool IsLoaded;
            public bool IsVisible;

            /// <summary>Placement đang hiện (hoặc yêu cầu load gần nhất) — nhiều placement có thể dùng chung một unit.</summary>
            public string Where;

            /// <summary>Placement đang chờ kết quả load; null = callback là của auto-refresh.</summary>
            public string PendingWhere;
        }

        private readonly Dictionary<string, AdView> _views = new Dictionary<string, AdView>();
        private readonly Color _backgroundColor;

        public MaxBannerAd(AdUnitConfig config, Color backgroundColor) : base(config, AdUnitType.Banner, "MAX")
        {
            _backgroundColor = backgroundColor;

            MaxSdkCallbacks.Banner.OnAdLoadedEvent += HandleLoaded;
            MaxSdkCallbacks.Banner.OnAdLoadFailedEvent += HandleLoadFailed;
            MaxSdkCallbacks.Banner.OnAdRevenuePaidEvent += HandleRevenuePaid;
            MaxSdkCallbacks.MRec.OnAdLoadedEvent += HandleLoaded;
            MaxSdkCallbacks.MRec.OnAdLoadFailedEvent += HandleLoadFailed;
            MaxSdkCallbacks.MRec.OnAdRevenuePaidEvent += HandleRevenuePaid;
        }

        public void Dispose()
        {
            MaxSdkCallbacks.Banner.OnAdLoadedEvent -= HandleLoaded;
            MaxSdkCallbacks.Banner.OnAdLoadFailedEvent -= HandleLoadFailed;
            MaxSdkCallbacks.Banner.OnAdRevenuePaidEvent -= HandleRevenuePaid;
            MaxSdkCallbacks.MRec.OnAdLoadedEvent -= HandleLoaded;
            MaxSdkCallbacks.MRec.OnAdLoadFailedEvent -= HandleLoadFailed;
            MaxSdkCallbacks.MRec.OnAdRevenuePaidEvent -= HandleRevenuePaid;

            foreach (var view in _views.Values)
            {
                if (view.IsMRec) MaxSdk.DestroyMRec(view.UnitId);
                else MaxSdk.DestroyBanner(view.UnitId);
            }
            _views.Clear();
        }

        /// <summary>Banner không chạy waterfall floor. Đã có ad thì để MAX tự refresh, không nạp chồng.</summary>
        public override void Load(string where = null)
        {
            if (!IsAvailable(where)) LoadByFloor(where, EcpmFloor.All);
        }

        public override bool IsAvailable(string where = null)
        {
            var view = FindView(where);
            return view != null && view.IsLoaded;
        }

        protected override void RequestAdInternal(string unitId, string where, EcpmFloor floor)
        {
            if (_views.TryGetValue(unitId, out var view))
            {
                view.PendingWhere = Normalize(where);
                SetAutoRefresh(view, false);
                if (view.IsMRec) MaxSdk.LoadMRec(unitId);
                else MaxSdk.LoadBanner(unitId);
                return;
            }

            CreateView(_config.GetEntry(_adType, where, floor), Normalize(where));
        }

        public void Show(string where)
        {
            var view = FindView(where);
            if (view == null || !view.IsLoaded)
            {
                Load(where);
                return;
            }

            view.Where = Normalize(where);
            view.IsVisible = true;
            NotifyAdDisplayed(where);

            if (view.IsMRec)
            {
                MaxSdk.SetMRecPlacement(view.UnitId, view.Where);
                MaxSdk.ShowMRec(view.UnitId);
            }
            else
            {
                MaxSdk.SetBannerPlacement(view.UnitId, view.Where);
                MaxSdk.ShowBanner(view.UnitId);
            }
            SetAutoRefresh(view, true);
        }

        public void Hide(string where)
        {
            var view = FindView(where);
            // View dùng chung unit đang hiện cho placement khác thì lệnh Hide này không phải của nó.
            if (view == null || !view.IsVisible || view.Where != Normalize(where)) return;

            view.IsVisible = false;
            if (view.IsMRec) MaxSdk.HideMRec(view.UnitId);
            else MaxSdk.HideBanner(view.UnitId);
            SetAutoRefresh(view, false);
        }

        public void Restore(string where) => Show(where);

        /// <summary>Create tự nạp ad đầu tiên và tạo view ở trạng thái ẩn; chỉ Show mới đưa banner lên màn hình.</summary>
        private void CreateView(AdUnitIdEntry entry, string where)
        {
            var view = new AdView
            {
                UnitId = entry.Id,
                IsMRec = entry.BannerSize == BannerSize.MediumRectangle,
                Where = where,
                PendingWhere = where
            };
            _views[view.UnitId] = view;

            var position = entry.CollapsiblePlacement == CollapsibleBannerPlacement.Top
                ? MaxSdkBase.AdViewPosition.TopCenter
                : MaxSdkBase.AdViewPosition.BottomCenter;
            var configuration = new MaxSdkBase.AdViewConfiguration(position)
            {
                IsAdaptive = entry.BannerSize == BannerSize.Adaptive
            };

            // Tắt refresh trước khi Create (thứ tự plugin hỗ trợ): ad đầu tiên vẫn được nạp, nhưng banner chỉ preload
            // sẽ không đốt request/impression trong lúc còn ẩn. Show bật lại.
            SetAutoRefresh(view, false);

            if (view.IsMRec)
            {
                MaxSdk.SetMRecPlacement(view.UnitId, where);
                MaxSdk.CreateMRec(view.UnitId, configuration);
                return;
            }

            MaxSdk.SetBannerPlacement(view.UnitId, where);
            MaxSdk.CreateBanner(view.UnitId, configuration);
            // MAX yêu cầu banner có nền đục mới "fully functional"; alpha = 0 nghĩa là project chủ động không đặt.
            if (_backgroundColor.a > 0f) MaxSdk.SetBannerBackgroundColor(view.UnitId, _backgroundColor);
        }

        private void HandleLoaded(string unitId, MaxSdkBase.AdInfo info)
        {
            if (!_views.TryGetValue(unitId, out var view)) return;

            bool isRefresh = view.IsLoaded;
            string where = view.PendingWhere ?? view.Where;
            view.IsLoaded = true;
            view.PendingWhere = null;

            if (!isRefresh) HandleLoadSuccess(unitId, where);
        }

        private void HandleLoadFailed(string unitId, MaxSdkBase.ErrorInfo error)
        {
            // Auto-refresh lỗi thì ad cũ vẫn còn trên màn hình và MAX tự thử lại ở chu kỳ sau.
            if (!_views.TryGetValue(unitId, out var view) || view.PendingWhere == null) return;

            string where = view.PendingWhere;
            view.PendingWhere = null;
            HandleLoadFailed(unitId, where, EcpmFloor.All, $"{error.Code}: {error.Message}");
        }

        private void HandleRevenuePaid(string unitId, MaxSdkBase.AdInfo info)
        {
            if (!_views.TryGetValue(unitId, out var view)) return;
            string where = string.IsNullOrEmpty(info.Placement) ? view.Where : info.Placement;
            TrackRevenue(unitId, where, view.IsMRec ? "MRec" : "Banner", info.Revenue, adNetwork: info.NetworkName);
        }

        private static void SetAutoRefresh(AdView view, bool enabled)
        {
            if (view.IsMRec)
            {
                if (enabled) MaxSdk.StartMRecAutoRefresh(view.UnitId);
                else MaxSdk.StopMRecAutoRefresh(view.UnitId);
                return;
            }

            if (enabled) MaxSdk.StartBannerAutoRefresh(view.UnitId);
            else MaxSdk.StopBannerAutoRefresh(view.UnitId);
        }

        private AdView FindView(string where)
        {
            string unitId = _config.ResolveUnitId(_adType, where, EcpmFloor.All);
            return !string.IsNullOrEmpty(unitId) && _views.TryGetValue(unitId, out var view) ? view : null;
        }

        private static string Normalize(string where) => string.IsNullOrEmpty(where) ? DefaultWhere : where;
    }
}
#endif
