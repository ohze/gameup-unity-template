#if MAXSDK_DEPENDENCIES_INSTALLED
using System;
using System.Collections.Generic;

namespace GameUp.SDK
{
    public class MaxRewardedAd : MaxAdFormat, IRewardedAd
    {
        /// <summary>
        /// Gate của lần show gần nhất theo unit. Giữ lại cả sau khi ad đóng vì MAX có thể bắn
        /// OnAdReceivedRewardEvent SAU OnAdHiddenEvent; gỡ khi gate đã chốt kết quả.
        /// </summary>
        private readonly Dictionary<string, RewardedShowGate> _gates = new Dictionary<string, RewardedShowGate>();

        public MaxRewardedAd(AdUnitConfig config) : base(config, AdUnitType.RewardedVideo)
        {
            MaxSdkCallbacks.Rewarded.OnAdLoadedEvent += HandleLoaded;
            MaxSdkCallbacks.Rewarded.OnAdLoadFailedEvent += HandleLoadFailed;
            MaxSdkCallbacks.Rewarded.OnAdHiddenEvent += HandleHidden;
            MaxSdkCallbacks.Rewarded.OnAdDisplayFailedEvent += HandleDisplayFailed;
            MaxSdkCallbacks.Rewarded.OnAdReceivedRewardEvent += HandleReward;
            MaxSdkCallbacks.Rewarded.OnAdRevenuePaidEvent += HandleRevenuePaid;
        }

        public override void Dispose()
        {
            MaxSdkCallbacks.Rewarded.OnAdLoadedEvent -= HandleLoaded;
            MaxSdkCallbacks.Rewarded.OnAdLoadFailedEvent -= HandleLoadFailed;
            MaxSdkCallbacks.Rewarded.OnAdHiddenEvent -= HandleHidden;
            MaxSdkCallbacks.Rewarded.OnAdDisplayFailedEvent -= HandleDisplayFailed;
            MaxSdkCallbacks.Rewarded.OnAdReceivedRewardEvent -= HandleReward;
            MaxSdkCallbacks.Rewarded.OnAdRevenuePaidEvent -= HandleRevenuePaid;
        }

        public override void Show(string where, Action onSuccess, Action onFail)
        {
            string unitId = FindReadyUnit(where);
            if (unitId == null)
            {
                base.Show(where, onSuccess, onFail);
                return;
            }

            RewardedShowGate gate = null;
            gate = new RewardedShowGate(where, onSuccess, onFail, () => RemoveGate(unitId, gate));
            _gates[unitId] = gate;
            ShowReadyUnit(unitId, where, gate.MarkClosed, gate.MarkDisplayFailed);
        }

        protected override bool IsUnitReady(string unitId) => MaxSdk.IsRewardedAdReady(unitId);
        protected override void LoadUnit(string unitId) => MaxSdk.LoadRewardedAd(unitId);
        protected override void ShowUnit(string unitId, string where) => MaxSdk.ShowRewardedAd(unitId, where);

        // Đi qua cùng hàng đợi với MarkClosed để giữ đúng thứ tự MAX đã bắn event.
        private void HandleReward(string unitId, MaxSdkBase.Reward reward, MaxSdkBase.AdInfo info)
        {
            if (_gates.TryGetValue(unitId, out var gate)) MainThreadDispatcher.Enqueue(gate.MarkEarned);
        }

        /// <summary>Lần show mới trên cùng unit có thể đã thay gate trong lúc gate cũ còn chờ reward muộn → chỉ gỡ đúng gate của mình.</summary>
        private void RemoveGate(string unitId, RewardedShowGate gate)
        {
            if (_gates.TryGetValue(unitId, out var current) && current == gate) _gates.Remove(unitId);
        }

        private void HandleRevenuePaid(string unitId, MaxSdkBase.AdInfo info) =>
            TrackMaxRevenue(unitId, info, $"Rewarded_{FloorOf(unitId)}");
    }
}
#endif
