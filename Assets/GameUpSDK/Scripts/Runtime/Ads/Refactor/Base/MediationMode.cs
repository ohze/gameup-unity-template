namespace GameUp.SDK
{
    /// <summary>Cách <see cref="AdsManager"/> dùng các mạng quảng cáo đã cài SDK.</summary>
    public enum MediationMode
    {
        /// <summary>
        /// Dùng mọi mạng đã cài theo thứ tự ưu tiên: mạng trên chưa có ad thì lấy mạng dưới.
        /// Mỗi mạng tự tải sẵn ad của mình, nên cùng một format có thể bị request ở nhiều mạng.
        /// </summary>
        Waterfall,

        /// <summary>
        /// Chỉ mạng đầu danh sách ưu tiên được init, tải và hiện ad; mạng khác không init nên không request gì.
        /// SDK AdMob vẫn nằm trong project để hiện CMP/GDPR (UMP chạy độc lập với việc init mạng AdMob).
        /// </summary>
        Single
    }
}
