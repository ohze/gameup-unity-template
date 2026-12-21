namespace GameUp.SDK.Editor
{
    /// <summary>ID quảng cáo mẫu công khai của Google. MAX và LevelPlay không có ID mẫu dùng chung.</summary>
    public static class GameUpTestAdUnits
    {
        private const string Publisher = "ca-app-pub-3940256099942544";

        public static void Apply(AdmobAdsSettings admob)
        {
            admob.appIdAndroid = $"{Publisher}~3347511713";
            admob.appIdIOS = $"{Publisher}~1458002511";
            admob.units = new AdUnitConfigSet
            {
                banner = Create("9214589741", "2435281174"),
                interstitial = Create("1033173712", "4411468910"),
                rewarded = Create("5224354917", "1712485313"),
                appOpen = Create("9257395921", "5575463023"),
                nativeAd = Create("2247696110", "3986624511"),
                nativeOverlay = Create("2247696110", "3986624511")
            };
        }

        private static AdUnitConfig Create(string android, string ios) => new AdUnitConfig
        {
            defaultIdAndroid_All = $"{Publisher}/{android}",
            defaultIdIOS_All = $"{Publisher}/{ios}"
        };
    }
}
