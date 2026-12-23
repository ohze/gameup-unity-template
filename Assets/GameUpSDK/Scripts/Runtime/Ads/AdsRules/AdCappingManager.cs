using System.Collections.Generic;
using GameUp.Core;
using UnityEngine;

namespace GameUp.SDK
{
    public class AdCappingManager : MonoSingleton<AdCappingManager>
    {
        private readonly Dictionary<AdUnitType, float> _cappingLimits = new Dictionary<AdUnitType, float>();
        private readonly Dictionary<AdUnitType, float> _currentTimers = new Dictionary<AdUnitType, float>();

        // Đệm key dùng lại mỗi frame: không ghi được vào Dictionary trong lúc đang duyệt nó, mà tạo
        // List mới mỗi frame thì sinh rác liên tục suốt cả phiên chơi.
        private readonly List<AdUnitType> _timerKeys = new List<AdUnitType>();
        
        private int _pauseRequests = 0;

        [SerializeField] private float defaultCappingTime = 45f;

        protected override void Awake()
        {
            base.Awake();
            DontDestroyOnLoad(gameObject);
        }
        
        private void Update()
        {
            if (_pauseRequests > 0) return;

            float dt = Time.unscaledDeltaTime;
            _timerKeys.Clear();
            _timerKeys.AddRange(_currentTimers.Keys);
            for (int i = 0; i < _timerKeys.Count; i++)
            {
                _currentTimers[_timerKeys[i]] += dt;
            }
        }
        
        public void SetCappingLimit(AdUnitType groupId, float limit, float seconds)
        {
            _cappingLimits[groupId] = limit;
            _currentTimers.TryAdd(groupId, seconds);
        }

        public bool IsCappingReady(AdUnitType groupId = AdUnitType.Interstitial)
        {
            float limit = _cappingLimits.GetValueOrDefault(groupId, defaultCappingTime);
            float current = _currentTimers.GetValueOrDefault(groupId, 0f);
            GULogger.Log("GameUp", $"AdUnit: {groupId} current: {current} - limit: {limit}");
            return current >= limit;
        }

        public void ResetCapping(AdUnitType adUnitType)
        {
            if (_currentTimers.ContainsKey(adUnitType))
            {
                _currentTimers[adUnitType] = 0;
            }
        }

        public void PauseAllCapping() => _pauseRequests++;
        public void ResumeAllCapping() { _pauseRequests--; if (_pauseRequests < 0) _pauseRequests = 0; }
        public bool IsAnyAdShowing => _pauseRequests > 0;
    }
}