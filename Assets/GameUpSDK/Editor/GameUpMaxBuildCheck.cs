#if MAXSDK_DEPENDENCIES_INSTALLED
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AppLovinMax.Scripts.IntegrationManager.Editor;
using GameUp.SDK.Editor.Setup;
using GameUp.SDK.Installer;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace GameUp.SDK.Editor
{
    /// <summary>
    /// Đồng bộ key và soát cấu hình AppLovin MAX trước khi build. Chỉ cảnh báo, không chặn build — các lỗi này không làm
    /// hỏng build nhưng khiến MAX không có ad, và chỉ lộ ra khi xem dashboard.
    /// </summary>
    public class GameUpMaxBuildCheck : IPreprocessBuildWithReport
    {
        private const string SetupHint = "Sửa ở GameUp → SDK → Setup.";
        private const string InternalSettingsPath = "ProjectSettings/AppLovinInternalSettings.json";

        /// <summary>Chạy trước mọi bước build của plugin MAX, vốn đọc AppLovinSettings.</summary>
        public int callbackOrder => int.MinValue;

        public void OnPreprocessBuild(BuildReport report)
        {
            var target = report.summary.platform;
            if (target != BuildTarget.Android && target != BuildTarget.iOS) return;

            var config = GameUpAdsConfig.Instance;
            if (config == null) return;

            MaxSettingsSync.Push(config);

            bool isRelease = (report.summary.options & BuildOptions.Development) == 0;
            foreach (string issue in CollectIssues(config, target == BuildTarget.iOS, isRelease))
                Debug.LogWarning($"[GameUpSDK] MAX: {issue}");
        }

        internal static List<string> CollectIssues(GameUpAdsConfig config, bool isIOS, bool isRelease)
        {
            var issues = new List<string>();
            var settings = FindSettings();

            if (string.IsNullOrWhiteSpace(config.max.sdkKey) && string.IsNullOrWhiteSpace(settings != null ? settings.SdkKey : null))
                issues.Add($"Chưa có SDK Key — MAX sẽ không init được. {SetupHint}");

            CollectUnitIssues(config.max.units, isIOS, issues);
            CollectAdapterIssues(config, settings, isIOS, issues);
            CollectConsentIssues(issues);
            CollectUnusedAdMobAdapterIssues(config, issues);

            if (isRelease && config.max.showMediationDebugger)
                issues.Add($"Mediation Debugger đang bật trong build release — người chơi sẽ thấy màn hình debug khi mở app. {SetupHint}");
            if (isRelease && config.max.verboseLogging)
                issues.Add($"Verbose Logging đang bật trong build release. {SetupHint}");
            return issues;
        }

        /// <summary>Không dùng <c>AppLovinSettings.Instance</c>: getter đó tự TẠO asset, mà hàm này còn chạy khi chỉ mở cửa sổ Setup.</summary>
        private static AppLovinSettings FindSettings()
        {
            string[] guids = AssetDatabase.FindAssets($"t:{nameof(AppLovinSettings)}");
            return guids.Length == 0 ? null : AssetDatabase.LoadAssetAtPath<AppLovinSettings>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }

        private static void CollectUnitIssues(AdUnitConfigSet units, bool isIOS, List<string> issues)
        {
            var missing = new List<string>();
            foreach (var type in new[] { AdUnitType.Banner, AdUnitType.Interstitial, AdUnitType.RewardedVideo, AdUnitType.AppOpen })
            {
                if (!HasUnitId(units.Get(type), isIOS)) missing.Add(type.ToString());
            }
            if (missing.Count > 0)
                issues.Add($"Chưa có ad unit {(isIOS ? "iOS" : "Android")} cho: {string.Join(", ", missing)} (bỏ qua nếu không dùng). {SetupHint}");
        }

        private static bool HasUnitId(AdUnitConfig config, bool isIOS)
        {
            if (config.useMultiAdUnitIds) return config.GetPlacements(!isIOS).Any(p => p != null && p.HasAnyId());

            string high = isIOS ? config.defaultIdIOS_High : config.defaultIdAndroid_High;
            string medium = isIOS ? config.defaultIdIOS_Medium : config.defaultIdAndroid_Medium;
            string all = isIOS ? config.defaultIdIOS_All : config.defaultIdAndroid_All;
            return !string.IsNullOrWhiteSpace(all)
                   || (config.enableWaterfallFloor && (!string.IsNullOrWhiteSpace(high) || !string.IsNullOrWhiteSpace(medium)));
        }

        private static void CollectAdapterIssues(GameUpAdsConfig config, AppLovinSettings settings, bool isIOS, List<string> issues)
        {
            var missing = MaxAdapterCatalog.FindMissingNetworks(File.ReadAllText("Packages/manifest.json"), isIOS);
            if (missing.Count > 0)
                issues.Add($"Thiếu adapter mặc định: {string.Join(", ", missing)}. Cài ở GameUp → SDK → Setup Dependencies → tab MAX Mediation.");

            string googleName = MaxAdapterCatalog.DefaultNetworks[0].DisplayName;
            string appId = isIOS ? config.admob.appIdIOS : config.admob.appIdAndroid;
            if (string.IsNullOrWhiteSpace(appId) && settings != null) appId = isIOS ? settings.AdMobIosAppId : settings.AdMobAndroidAppId;
            if (!missing.Contains(googleName) && string.IsNullOrWhiteSpace(appId))
                issues.Add($"Đã cài adapter {googleName} nhưng thiếu AdMob App ID — app sẽ crash khi mở. {SetupHint}");
        }

        /// <summary>Chỉ dùng MAX thì adapter mediation của AdMob không bao giờ chạy mà vẫn kéo SDK mạng vào build.</summary>
        private static void CollectUnusedAdMobAdapterIssues(GameUpAdsConfig config, List<string> issues)
        {
            if (!GameUpDependenciesWindow.IsMaxOnly(config, MediationPriority.GetInstalledProviders())) return;

            var adapters = GameUpDependenciesWindow.GetInstalledAdMobAdapterNames();
            if (adapters.Count > 0)
                issues.Add($"Đang chỉ dùng MAX nhưng còn {adapters.Count} adapter AdMob ({string.Join(", ", adapters)}) — build nặng thêm vô ích. " +
                           "Gỡ ở GameUp → SDK → Setup → Cài đặt chung & Thứ tự ưu tiên.");
        }

        private static void CollectConsentIssues(List<string> issues)
        {
            // File chưa có = mặc định (flow tắt); đọc qua Instance sẽ tự tạo file.
            bool isMaxFlowEnabled = File.Exists(InternalSettingsPath) && AppLovinInternalSettings.Instance.ConsentFlowEnabled;
#if ADMOB_DEPENDENCIES_INSTALLED
            if (isMaxFlowEnabled)
                issues.Add("Terms & Privacy Policy Flow của MAX đang bật trong khi GameUp đã chạy ATT + UMP — user sẽ bị hỏi consent hai lần. " +
                           "Tắt ở AppLovin → Integration Manager.");
#else
            if (!isMaxFlowEnabled)
                issues.Add("Project không có AdMob nên không có form consent GDPR (UMP). Bật Terms & Privacy Policy Flow ở AppLovin → Integration Manager " +
                           "nếu phát hành tại EEA / UK.");
#endif
        }
    }
}
#endif
