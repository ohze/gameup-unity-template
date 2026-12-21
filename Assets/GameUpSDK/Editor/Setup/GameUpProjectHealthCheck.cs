using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;

namespace GameUp.SDK.Editor.Setup
{
    /// <summary>
    /// Soát những lỗi cài đặt hay gặp nhất khi đưa SDK (UPM) vào một project mới: thứ làm crash lúc mở app, mất doanh thu,
    /// mất attribution hoặc hỏng Gradle — nhưng Editor không hề báo. Hiện ở GameUp → SDK → Setup và chạy trước mỗi build.
    /// </summary>
    public static class GameUpProjectHealthCheck
    {
        private const string AdmobTestPublisher = "ca-app-pub-3940256099942544";
        private const string AndroidPluginFolder = "Assets/Plugins/Android";
        private const string ManifestPath = "Packages/manifest.json";
        private const string SetupHint = "GameUp → SDK → Setup";

        private static readonly Regex AdmobAppIdRegex = new Regex(@"^ca-app-pub-\d{16}~\d+$");
        private static readonly string[] GradleTemplates = { "mainTemplate.gradle", "gradleTemplate.properties", "settingsTemplate.gradle" };

        /// <summary>Mọi vấn đề, gồm cả phần MMP / MAX vốn tự báo riêng lúc build.</summary>
        public static List<ConfigIssue> CollectAll(bool isIOS, bool isRelease)
        {
            var issues = Collect(isIOS);

            var sdkConfig = GameUpSdkConfig.Instance;
            if (sdkConfig != null) AddMessages(issues, "MMP", GameUpMmpBuildCheck.CollectIssues(sdkConfig, isIOS, isRelease));
#if MAXSDK_DEPENDENCIES_INSTALLED
            var adsConfig = GameUpAdsConfig.Instance;
            if (adsConfig != null) AddMessages(issues, "AppLovin MAX", GameUpMaxBuildCheck.CollectIssues(adsConfig, isIOS, isRelease));
#endif
            return issues;
        }

        public static List<ConfigIssue> Collect(bool isIOS)
        {
            var issues = new List<ConfigIssue>();
            CheckSdkInBuildScenes(issues);
            CheckImpressionSource(issues);
            CheckFirebaseFile(issues, isIOS);
            CheckAdmob(issues, isIOS);
            CheckLevelPlay(issues);
            CheckAppMetrica(issues);
            CheckLegacyUnityAds(issues);
            if (!isIOS)
            {
                CheckDebuggableManifest(issues);
                CheckGradle(issues);
            }
            return issues;
        }

        private static void CheckSdkInBuildScenes(List<ConfigIssue> issues)
        {
            var scenesWithSdk = new List<string>();
            string firstScene = null;
            foreach (var scene in EditorBuildSettings.scenes)
            {
                if (!scene.enabled || !File.Exists(scene.path)) continue;
                firstScene ??= scene.path;
                if (ContainsAdsManager(scene.path)) scenesWithSdk.Add(scene.path);
            }

            if (firstScene == null)
            {
                Add(issues, ConfigIssueSeverity.Warning, "Build Settings", "Chưa có scene nào được bật trong Build Settings.",
                    "Thêm scene load đầu tiên (có SDK prefab) vào Build Settings.");
                return;
            }

            if (scenesWithSdk.Count == 0)
            {
                Add(issues, ConfigIssueSeverity.Error, firstScene,
                    "Không scene nào trong Build Settings có SDK prefab — build sẽ không có quảng cáo và không log doanh thu.",
                    "Mở scene load đầu tiên rồi bấm \"Tạo SDK trong Scene\". Bỏ qua nếu project tự Instantiate SDK prefab lúc chạy.");
                return;
            }

            if (scenesWithSdk[0] != firstScene)
                Add(issues, ConfigIssueSeverity.Warning, firstScene,
                    $"SDK prefab nằm ở \"{scenesWithSdk[0]}\" chứ không ở scene đầu tiên — mọi event và ad trước scene đó bị mất.",
                    "Chuyển SDK prefab sang scene load đầu tiên.");

            if (scenesWithSdk.Count > 1)
                Add(issues, ConfigIssueSeverity.Warning, "Build Settings",
                    $"SDK prefab có ở {scenesWithSdk.Count} scene: {string.Join(", ", scenesWithSdk)}.",
                    "Chỉ giữ một bản ở scene load đầu tiên.");
        }

        private static bool ContainsAdsManager(string scenePath)
        {
            foreach (string path in AssetDatabase.GetDependencies(scenePath, true))
            {
                if (path.EndsWith("/AdsManager.cs", StringComparison.Ordinal)
                    && AssetDatabase.LoadAssetAtPath<MonoScript>(path)?.GetClass() == typeof(AdsManager)) return true;
            }
            return false;
        }

        /// <summary>Editor không đọc được trạng thái liên kết trên web console nên chỉ nhắc MKT / dev xác nhận.</summary>
        private static void CheckImpressionSource(List<ConfigIssue> issues)
        {
#if FIREBASE_DEPENDENCIES_INSTALLED && ADMOB_DEPENDENCIES_INSTALLED
            var config = GameUpSdkConfig.Instance;
            if (config == null || config.isAdmobLinkedToFirebase) return;

            issues.Add(new ConfigIssue
            {
                Severity = ConfigIssueSeverity.Info,
                Location = "ad_impression",
                Target = config,
                Message = "SDK đang tự log ad_impression cho AdMob lên Firebase. Nếu app AdMob đã LIÊN KẾT với Firebase thì Google cũng tự log " +
                          "event này → doanh thu AdMob bị đếm đôi, tROAS trên Google Ads học sai.",
                Fix = "Kiểm tra AdMob → App settings → Linked services. Đã liên kết thì bấm nút bên dưới; chưa liên kết thì để nguyên.",
                AutoFixLabel = "Đã liên kết — tắt log tay",
                AutoFix = MarkAdmobLinked
            });
#endif
        }

#if FIREBASE_DEPENDENCIES_INSTALLED && ADMOB_DEPENDENCIES_INSTALLED
        private static void MarkAdmobLinked()
        {
            var config = GameUpSdkConfig.Instance;
            Undo.RecordObject(config, "AdMob linked to Firebase");
            config.isAdmobLinkedToFirebase = true;
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssetIfDirty(config);
        }
#endif

        private static void CheckFirebaseFile(List<ConfigIssue> issues, bool isIOS)
        {
#if FIREBASE_DEPENDENCIES_INSTALLED
            string fileName = isIOS ? "GoogleService-Info.plist" : "google-services.json";
            string[] files = Directory.GetFiles("Assets", fileName, SearchOption.AllDirectories);
            if (files.Length == 0)
            {
                Add(issues, ConfigIssueSeverity.Error, "Firebase",
                    $"Thiếu {fileName} — Firebase không init được: mất toàn bộ event, ad_impression và Remote Config.",
                    $"Tải {fileName} từ Firebase Console → Project settings và đặt vào thư mục Assets.");
                return;
            }

            string appId = PlayerSettings.GetApplicationIdentifier(isIOS ? NamedBuildTarget.iOS : NamedBuildTarget.Android);
            if (!ContainsAppId(File.ReadAllText(files[0]), appId, isIOS))
                Add(issues, ConfigIssueSeverity.Error, files[0].Replace('\\', '/'),
                    $"File không có app \"{appId}\" — dữ liệu sẽ không về đúng app Firebase (thường do chép file từ project khác).",
                    $"Tải lại {fileName} của đúng app, hoặc sửa lại {(isIOS ? "Bundle Identifier" : "Package Name")}.");

            if (files.Length > 1)
                Add(issues, ConfigIssueSeverity.Warning, "Firebase", $"Có {files.Length} file {fileName}: {string.Join(", ", files)}.",
                    "Chỉ giữ một file để không build nhầm app.");
#endif
        }

        /// <summary>File cấu hình Firebase có khai báo đúng app id này không.</summary>
        public static bool ContainsAppId(string fileContent, string appId, bool isIOS)
        {
            string id = Regex.Escape(appId ?? string.Empty);
            string pattern = isIOS
                ? $@"<key>BUNDLE_ID</key>\s*<string>{id}</string>"
                : $@"""package_name""\s*:\s*""{id}""";
            return Regex.IsMatch(fileContent, pattern);
        }

        /// <summary>App ID có dạng <c>ca-app-pub-…~…</c>. Dán nhầm ad unit ID (dấu "/") là app crash ngay khi mở.</summary>
        public static bool IsValidAdmobAppId(string appId) => AdmobAppIdRegex.IsMatch((appId ?? string.Empty).Trim());

        private static void CheckAdmob(List<ConfigIssue> issues, bool isIOS)
        {
#if ADMOB_DEPENDENCIES_INSTALLED
            var config = GameUpAdsConfig.Instance;
            if (config == null) return;

            string appId = isIOS ? config.admob.appIdIOS : config.admob.appIdAndroid;
            if (!IsValidAdmobAppId(appId))
                Add(issues, ConfigIssueSeverity.Error, "AdMob",
                    $"App ID {(isIOS ? "iOS" : "Android")} {(string.IsNullOrWhiteSpace(appId) ? "đang trống" : $"sai định dạng (\"{appId}\")")} — app crash ngay khi mở.",
                    $"Điền App ID dạng ca-app-pub-XXXXXXXXXXXXXXXX~YYYYYYYYYY ở {SetupHint} → AdMob rồi bấm Lưu.", config);

            if (EditorJsonUtility.ToJson(config).Contains(AdmobTestPublisher))
                Add(issues, ConfigIssueSeverity.Warning, "AdMob",
                    "Còn ID test của Google trong cấu hình — ad test không có doanh thu nên impression log ra toàn giá trị 0.",
                    "Thay bằng ID thật trước khi phát hành.", config);
#endif
        }

        private static void CheckLevelPlay(List<ConfigIssue> issues)
        {
#if LEVELPLAY_DEPENDENCIES_INSTALLED
            var config = GameUpAdsConfig.Instance;
            if (config != null && string.IsNullOrWhiteSpace(config.ironSource.appKey))
                Add(issues, ConfigIssueSeverity.Warning, "LevelPlay", "Đã cài LevelPlay nhưng chưa có App Key — mạng này sẽ không init.",
                    $"Điền App Key ở {SetupHint} → IronSource Mediation, hoặc gỡ LevelPlay ở Setup Dependencies.", config);
#endif
        }

        private static void CheckAppMetrica(List<ConfigIssue> issues)
        {
#if APPMETRICA_DEPENDENCIES_INSTALLED
            var config = GameUpSdkConfig.Instance;
            if (config != null && string.IsNullOrWhiteSpace(config.appMetrica.apiKey))
                Add(issues, ConfigIssueSeverity.Warning, "AppMetrica", "Đã cài AppMetrica nhưng chưa có API Key — không event nào được gửi.",
                    $"Điền API Key ở {SetupHint} → AppMetrica, hoặc gỡ AppMetrica ở Setup Dependencies.", config);
#endif
        }

        private static void CheckLegacyUnityAds(List<ConfigIssue> issues)
        {
            if (!File.Exists(ManifestPath) || !File.ReadAllText(ManifestPath).Contains("\"com.unity.ads\"")) return;
            Add(issues, ConfigIssueSeverity.Warning, "Packages",
                "Package \"com.unity.ads\" (Advertisement Legacy) đang cài cùng mediation — adapter Unity Ads đã kèm SDK riêng, build Android dễ lỗi \"Duplicate class com.unity3d…\".",
                "Gỡ Advertisement Legacy trong Package Manager.");
        }

        /// <summary>Adjust tự tạo manifest từ bản mẫu có sẵn debuggable khi project chưa có file này.</summary>
        private static void CheckDebuggableManifest(List<ConfigIssue> issues)
        {
            string path = $"{AndroidPluginFolder}/AndroidManifest.xml";
            if (!File.Exists(path) || !File.ReadAllText(path).Contains("android:debuggable=\"true\"")) return;

            Add(issues, ConfigIssueSeverity.Error, path,
                "Manifest đang ghi android:debuggable=\"true\" — Google Play từ chối bản build debug, và người khác gắn được debugger vào game.",
                "Xoá thuộc tính android:debuggable khỏi thẻ <application>.", AssetDatabase.LoadMainAssetAtPath(path));
        }

        private static void CheckGradle(List<ConfigIssue> issues)
        {
            var missing = new List<string>();
            foreach (string template in GradleTemplates)
            {
                if (!File.Exists($"{AndroidPluginFolder}/{template}")) missing.Add(template);
            }
            if (missing.Count > 0)
            {
                Add(issues, ConfigIssueSeverity.Warning, "Android Gradle",
                    $"Chưa bật custom template: {string.Join(", ", missing)}. EDM4U sẽ chép .aar vào Plugins/Android — nguyên nhân phổ biến nhất của lỗi \"Duplicate class\".",
                    "Player Settings → Android → Publishing Settings: bật Custom Main Gradle, Gradle Properties, Gradle Settings Template; rồi chạy Assets → External Dependency Manager → Android Resolver → Force Resolve.");
                return;
            }

            string[] resolved = Directory.GetFiles(AndroidPluginFolder, "com.google.android.gms.*.aar");
            if (resolved.Length > 0)
                Add(issues, ConfigIssueSeverity.Warning, "Android Gradle",
                    $"Còn {resolved.Length} file .aar do EDM4U chép từ trước trong {AndroidPluginFolder} dù đã dùng Gradle template — dễ trùng class.",
                    "Assets → External Dependency Manager → Android Resolver → Delete Resolved Libraries, rồi Force Resolve.");
        }

        private static void AddMessages(List<ConfigIssue> issues, string location, List<string> messages)
        {
            foreach (string message in messages)
                Add(issues, ConfigIssueSeverity.Warning, location, message, $"Xem {SetupHint}.");
        }

        private static void Add(List<ConfigIssue> issues, ConfigIssueSeverity severity, string location, string message, string fix,
            UnityEngine.Object target = null)
        {
            issues.Add(new ConfigIssue { Severity = severity, Location = location, Message = message, Fix = fix, Target = target });
        }
    }
}
