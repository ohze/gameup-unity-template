using System;

namespace GameUp.SDK
{
    /// <summary>
    /// Rải lệnh load của từng format ra nhiều thời điểm thay vì bắn cùng một frame. Mỗi LoadAll là
    /// vài lời gọi JNI + tạo WebView/AdLoader trên UI thread và mỗi request trả về lại kéo callback
    /// mediation về cùng lúc — dồn mọi format vào một frame ngay sau init là đỉnh tải main thread
    /// đúng lúc game còn đang load scene.
    /// </summary>
    public static class AdPreloadScheduler
    {
        /// <param name="interval">Giãn cách (giây, realtime) giữa hai lệnh load. 0 = load hết cùng lúc.</param>
        /// <param name="loads">Theo thứ tự ưu tiên; lệnh đầu tiên luôn chạy ngay.</param>
        public static void Schedule(float interval, params Action[] loads)
        {
            for (int i = 0; i < loads.Length; i++)
            {
                if (interval <= 0f || i == 0) loads[i]();
                else TimerHelper.Schedule(interval * i, loads[i]);
            }
        }
    }
}
