namespace GameUp.SDK.Installer
{
    /// <summary>Một mạng trong bộ mediation mặc định của AppLovin MAX.</summary>
    public sealed class MaxAdapterNetwork
    {
        public string DisplayName { get; }

        /// <summary>Tên mạng trong UPM registry của AppLovin (com.applovin.mediation.adapters.{Key}.android|ios).</summary>
        public string Key { get; }

        /// <summary>Thư mục adapter dưới MaxSdk/Mediation khi cài bằng Integration Manager vào Assets.</summary>
        public string Directory { get; }

        /// <summary>Thư mục adapter cùng mạng của AdMob (Assets/GoogleMobileAds/Mediation/...), null nếu AdMob không có.</summary>
        public string AdMobFolder { get; }

        public MaxAdapterNetwork(string displayName, string key, string directory, string adMobFolder)
        {
            DisplayName = displayName;
            Key = key;
            Directory = directory;
            AdMobFolder = adMobFolder;
        }

        public string GetPackageId(bool isIOS) => $"{MaxAdapterCatalog.PackagePrefix}{Key}.{(isIOS ? "ios" : "android")}";
    }
}
