namespace GameUp.SDK
{
    /// <summary>
    /// Tên định dạng ad thống nhất gửi lên analytics / MMP. Mỗi mediation ghi một kiểu ("Interstitial_High", "INTER",
    /// "rewarded_video", "NativeBanner_iOS"…) — gửi thẳng lên thì cùng một định dạng bị tách thành nhiều dòng báo cáo.
    /// </summary>
    public static class AdFormatName
    {
        public const string Banner = "banner";
        public const string MRec = "mrec";
        public const string Interstitial = "interstitial";
        public const string Rewarded = "rewarded";
        public const string AppOpen = "app_open";
        public const string Native = "native";
        public const string Unknown = "unknown";

        public static string Normalize(string rawFormat)
        {
            if (string.IsNullOrWhiteSpace(rawFormat)) return Unknown;

            string format = rawFormat.Trim().ToLowerInvariant();
            // Native xét trước banner: "NativeBanner_Android" là native ad.
            if (format.Contains("native")) return Native;
            if (format.Contains("mrec")) return MRec;
            if (format.Contains("reward")) return Rewarded;
            if (format.Contains("inter")) return Interstitial;
            if (format.Contains("appopen") || format.Contains("app_open")) return AppOpen;
            return format.Contains("banner") ? Banner : format;
        }
    }
}
