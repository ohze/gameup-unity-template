using UnityEngine;

namespace GameUp.IAP
{
    /// <summary>
    /// Ghi nhớ xuống máy các sản phẩm người chơi đã bấm mua mà chưa có kết quả. Không có nó thì lượt mua được duyệt ở phiên sau
    /// (tiền mặt, Ask to Buy, app bị tắt giữa chừng) không phân biệt được với order store gửi lại, nên mất log doanh thu.
    /// </summary>
    public static class PendingPurchaseStore
    {
        private const string KeyPrefix = "gameup_iap_started_";
        private const int NoLevel = -1;

        public static void MarkStarted(string productId, int? level)
        {
            if (string.IsNullOrWhiteSpace(productId)) return;
            PlayerPrefs.SetInt(KeyPrefix + productId, level ?? NoLevel);
            PlayerPrefs.Save();
        }

        /// <summary>true đúng một lần cho mỗi lần <see cref="MarkStarted"/>.</summary>
        public static bool TryTake(string productId, out int? level)
        {
            level = null;
            if (string.IsNullOrWhiteSpace(productId) || !PlayerPrefs.HasKey(KeyPrefix + productId)) return false;

            int saved = PlayerPrefs.GetInt(KeyPrefix + productId);
            if (saved != NoLevel) level = saved;
            Clear(productId);
            return true;
        }

        public static void Clear(string productId)
        {
            if (string.IsNullOrWhiteSpace(productId)) return;
            PlayerPrefs.DeleteKey(KeyPrefix + productId);
            PlayerPrefs.Save();
        }
    }
}
