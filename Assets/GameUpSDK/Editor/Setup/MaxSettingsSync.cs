#if MAXSDK_DEPENDENCIES_INSTALLED
using UnityEditor;
#endif

namespace GameUp.SDK.Editor.Setup
{
    /// <summary>
    /// Chép SDK Key và AdMob App ID từ <see cref="GameUpAdsConfig"/> sang AppLovinSettings — nơi MAX đọc lúc build để ghi vào
    /// AndroidManifest / Info.plist (MaxSdk.SetSdkKey lúc runtime đã deprecated). Ô để trống bên GameUp thì giữ nguyên giá trị
    /// đã điền trong Integration Manager.
    /// </summary>
    public static class MaxSettingsSync
    {
        public static void Push(GameUpAdsConfig source)
        {
#if MAXSDK_DEPENDENCIES_INSTALLED
            if (source == null) return;

            bool hasValue = !string.IsNullOrWhiteSpace(source.max.sdkKey)
                            || !string.IsNullOrWhiteSpace(source.admob.appIdAndroid)
                            || !string.IsNullOrWhiteSpace(source.admob.appIdIOS);
            if (!hasValue) return;

            var settings = AppLovinSettings.Instance;
            if (settings == null) return;

            string sdkKey = Choose(source.max.sdkKey, settings.SdkKey);
            string androidAppId = Choose(source.admob.appIdAndroid, settings.AdMobAndroidAppId);
            string iosAppId = Choose(source.admob.appIdIOS, settings.AdMobIosAppId);
            if (sdkKey == settings.SdkKey && androidAppId == settings.AdMobAndroidAppId && iosAppId == settings.AdMobIosAppId) return;

            settings.SdkKey = sdkKey;
            settings.AdMobAndroidAppId = androidAppId;
            settings.AdMobIosAppId = iosAppId;
            settings.SaveAsync();
            AssetDatabase.SaveAssetIfDirty(settings);
#endif
        }

#if MAXSDK_DEPENDENCIES_INSTALLED
        private static string Choose(string preferred, string current) =>
            string.IsNullOrWhiteSpace(preferred) ? current : preferred.Trim();
#endif
    }
}
