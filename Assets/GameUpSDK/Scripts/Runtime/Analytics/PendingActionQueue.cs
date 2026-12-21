using System;
using System.Collections.Generic;
using GameUp.Core;

namespace GameUp.SDK
{
    /// <summary>Giữ các lệnh gọi tới một SDK chưa init xong rồi chạy lại đúng thứ tự. Chỉ dùng trên main thread.</summary>
    public sealed class PendingActionQueue
    {
        private readonly Queue<Action> _actions = new Queue<Action>();
        private readonly int _capacity;

        public PendingActionQueue(int capacity)
        {
            _capacity = capacity;
        }

        public int Count => _actions.Count;

        /// <returns>false nếu hàng đợi đầy và lệnh bị bỏ.</returns>
        public bool TryEnqueue(Action action)
        {
            if (action == null || _actions.Count >= _capacity) return false;
            _actions.Enqueue(action);
            return true;
        }

        /// <summary>Chạy hết hàng đợi; một lệnh lỗi không chặn các lệnh sau.</summary>
        public void Flush()
        {
            while (_actions.Count > 0)
            {
                try
                {
                    _actions.Dequeue().Invoke();
                }
                catch (Exception e)
                {
                    GULogger.Exception(e, "GameUp PendingActionQueue");
                }
            }
        }

        public void Clear() => _actions.Clear();
    }
}
