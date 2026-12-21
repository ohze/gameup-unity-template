using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using GameUp.SDK.Editor.Setup;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GameUp.SDK.Editor
{
    /// <summary>
    /// Build APK chỉ có SDK + <see cref="AdsExample"/> với ID quảng cáo mẫu của Google để thử trên máy thật.
    /// Mọi config / setting bị đổi trong lúc build được trả lại nguyên trạng, kể cả khi build lỗi.
    /// </summary>
    public static class GameUpTestBuild
    {
        private const string OutputPath = "TestBuild/GameUpAdsTest.apk";
        private const string SceneFolder = "Assets/GameUpTestBuildTemp";
        private const string ScenePath = SceneFolder + "/AdsTest.unity";
        private const string LogDefine = "ENABLE_LOG";

        /// <summary>SDK bên thứ ba tự sinh lúc build; project chưa có sẵn thì build xong phải dọn.</summary>
        private static readonly string[] GeneratedPaths =
        {
            "Assets/Plugins/Android/AndroidManifest.xml",
            "Assets/Plugins/Android/FirebaseCrashlytics.androidlib"
        };

        private const string AndroidPluginFolder = "Assets/Plugins/Android";
        private const string GradleBackupPattern = "mainTemplate.gradle.backup*";

        [MenuItem("GameUp/SDK/Bản test quảng cáo/Build APK (ID mẫu của Google)", priority = 60)]
        private static void BuildApk() => Build(BuildOptions.Development);

        [MenuItem("GameUp/SDK/Bản test quảng cáo/Build và chạy trên máy đang cắm", priority = 61)]
        private static void BuildAndRun() => Build(BuildOptions.Development | BuildOptions.AutoRunPlayer);

        private static void Build(BuildOptions options)
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                Debug.LogError("[GameUp.SDK] Bản test chỉ hỗ trợ Android. Đổi platform trong Build Profiles rồi thử lại.");
                return;
            }

            if (HasUntitledScene() && (SceneManager.sceneCount > 1 || SceneManager.GetActiveScene().isDirty))
            {
                Debug.LogError("[GameUp.SDK] Đang mở scene chưa lưu (Untitled). Lưu hoặc đóng scene đó rồi build lại.");
                return;
            }

            // Ghi xuống đĩa trước khi sao lưu, nếu không bản khôi phục sẽ thiếu thay đổi chưa lưu của dev.
            AssetDatabase.SaveAssets();
            var backups = ReadFiles(GameUpSetupPaths.AdsConfigAssetPath, GameUpSetupPaths.SdkConfigAssetPath, GameUpSetupPaths.PathGoogleMobileAdsSettings,
                "Assets/Plugins/Android/mainTemplate.gradle", "Assets/Plugins/Android/settingsTemplate.gradle",
                "Assets/Plugins/Android/gradleTemplate.properties", "ProjectSettings/AndroidResolverDependencies.xml",
                // GMA ghi App ID mẫu vào manifest này lúc build, Crashlytics ghi build id: sót lại là lọt vào commit của game.
                "Assets/Plugins/Android/GoogleMobileAdsPlugin.androidlib/AndroidManifest.xml",
                "Assets/Plugins/Android/FirebaseCrashlytics.androidlib/res/values/crashlytics_build_id.xml");
            var missingPaths = Array.FindAll(GeneratedPaths, path => !File.Exists(path) && !Directory.Exists(path));
            var architectures = PlayerSettings.Android.targetArchitectures;
            var backend = PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android);
            bool isAppBundle = EditorUserBuildSettings.buildAppBundle;
            bool useCustomKeystore = PlayerSettings.Android.useCustomKeystore;
            var gradleBackups = FindGradleBackups();

            try
            {
                // Cấu hình giống bản phát hành: IL2CPP + ARM64 mới lộ lỗi code stripping / thiếu thư viện native.
                SetBackend(ScriptingImplementation.IL2CPP);
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
                EditorUserBuildSettings.buildAppBundle = false;
                if (useCustomKeystore && IsKeystorePasswordMissing())
                {
                    Debug.LogWarning("[GameUp.SDK] Chưa nhập mật khẩu keystore nên bản test ký bằng key debug. Máy đang cài bản ký key thật " +
                                     "sẽ từ chối cài đè: nhập mật khẩu ở Player Settings → Publishing Settings rồi build lại, hoặc gỡ game trên máy (mất save).");
                    PlayerSettings.Android.useCustomKeystore = false;
                }
                ApplyTestIds();
                ResolveAndroidDependencies();
                CreateTestScene();

                CreateOutputFolder();
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    locationPathName = OutputPath,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = options,
                    extraScriptingDefines = new[] { LogDefine }
                });
                LogResult(report);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
            finally
            {
                SetBackend(backend);
                PlayerSettings.Android.targetArchitectures = architectures;
                EditorUserBuildSettings.buildAppBundle = isAppBundle;
                if (PlayerSettings.Android.useCustomKeystore != useCustomKeystore)
                    PlayerSettings.Android.useCustomKeystore = useCustomKeystore;
                // File backup do plugin ghi thẳng xuống đĩa, AssetDatabase chưa thấy thì không xoá được.
                AssetDatabase.Refresh();
                AssetDatabase.DeleteAsset(SceneFolder);
                foreach (string path in missingPaths) AssetDatabase.DeleteAsset(path);
                foreach (string path in FindGradleBackups())
                {
                    if (Array.IndexOf(gradleBackups, path) < 0) AssetDatabase.DeleteAsset(path);
                }
                AssetDatabase.SaveAssets();
                foreach (var backup in backups) File.WriteAllBytes(backup.Key, backup.Value);
                AssetDatabase.Refresh();
                GameUpAdsConfig.ClearCache();
                GameUpSdkConfig.ClearCache();
            }
        }

        /// <summary>Gán lại đúng giá trị mặc định vẫn làm ProjectSettings.asset có thêm dòng, nên chỉ gán khi khác.</summary>
        private static void SetBackend(ScriptingImplementation backend)
        {
            if (PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android) != backend)
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, backend);
        }

        /// <summary>Thư mục tự bỏ qua chính nó khỏi git: APK và symbol IL2CPP nặng hơn 1 GB, .gitignore của từng game chưa chắc có.</summary>
        private static void CreateOutputFolder()
        {
            string folder = Path.GetDirectoryName(OutputPath);
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, ".gitignore"), "*\n");
        }

        private static bool IsKeystorePasswordMissing() =>
            string.IsNullOrEmpty(PlayerSettings.Android.keystorePass) || string.IsNullOrEmpty(PlayerSettings.Android.keyaliasPass);

        /// <summary>Mỗi lần build có plugin đẻ thêm mainTemplate.gradle.backup, .backup2, .backup3… vào project.</summary>
        private static string[] FindGradleBackups()
        {
            if (!Directory.Exists(AndroidPluginFolder)) return Array.Empty<string>();
            var files = Directory.GetFiles(AndroidPluginFolder, GradleBackupPattern);
            return Array.ConvertAll(Array.FindAll(files, file => !file.EndsWith(".meta")), file => file.Replace('\\', '/'));
        }

        private static Dictionary<string, byte[]> ReadFiles(params string[] paths)
        {
            var files = new Dictionary<string, byte[]>();
            foreach (string path in paths)
            {
                if (File.Exists(path)) files[path] = File.ReadAllBytes(path);
            }
            return files;
        }

        private static void ApplyTestIds()
        {
            var config = GameUpAdsConfigAsset.GetOrCreate();
            GameUpTestAdUnits.Apply(config.admob);
            config.appOpenOnColdStart = false;
            // MAX in GAID của máy ra log khi bật verbose — cần nó để khai máy test.
            config.max.verboseLogging = true;
            if (!string.IsNullOrWhiteSpace(config.max.sdkKey) && config.max.testDevices.Count == 0)
                Debug.LogWarning("[GameUp.SDK] MAX không có ID mẫu nên bản test sẽ hiện quảng cáo THẬT — đừng bấm vào. Lấy GAID ở dòng 'GAID' trong " +
                                 "logcat AppLovinSdk, thêm vào Setup → MAX → Test Devices rồi build lại để nhận quảng cáo test.");
            EditorUtility.SetDirty(config);
            GameUpAdsConfigAsset.PushAdmobAppIdsToGoogleSettings(config);

            // Lượt cài và doanh thu của bản test không được lẫn vào số liệu Production trên Adjust.
            var sdkConfig = GameUpSdkConfigAsset.GetOrCreate();
            sdkConfig.adjust.sandbox = true;
            EditorUtility.SetDirty(sdkConfig);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Gradle template loại trừ .so theo kiến trúc lúc resolve; đổi sang ARM64 mà không resolve lại là app thiếu thư viện native.</summary>
        private static void ResolveAndroidDependencies()
        {
            var resolver = Type.GetType("GooglePlayServices.PlayServicesResolver, Google.JarResolver");
            var resolve = resolver?.GetMethod("ResolveSync", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(bool) }, null);
            if (resolve == null)
            {
                Debug.LogWarning("[GameUp.SDK] Không thấy External Dependency Manager, bỏ qua bước resolve.");
                return;
            }
            if (!(bool)resolve.Invoke(null, new object[] { true })) throw new BuildFailedException("Android Resolver báo lỗi, xem Console.");
        }

        private static void CreateTestScene()
        {
            if (!AssetDatabase.IsValidFolder(SceneFolder)) AssetDatabase.CreateFolder("Assets", Path.GetFileName(SceneFolder));
            // Unity không cho mở thêm scene khi đang có scene Untitled, nên scene trống đó được thay rồi tạo lại sau.
            bool replacesUntitledScene = HasUntitledScene();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,
                replacesUntitledScene ? NewSceneMode.Single : NewSceneMode.Additive);
            try
            {
                var sdkPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GameUpSetupPaths.PathSDK);
                if (sdkPrefab == null) throw new BuildFailedException($"Không thấy {GameUpSetupPaths.PathSDK}.");
                PrefabUtility.InstantiatePrefab(sdkPrefab, scene);

                var camera = new GameObject("Camera", typeof(Camera));
                camera.GetComponent<Camera>().clearFlags = CameraClearFlags.SolidColor;
                EditorSceneManager.MoveGameObjectToScene(camera, scene);
                EditorSceneManager.MoveGameObjectToScene(new GameObject("AdsExample", typeof(AdsExample)), scene);
                if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new BuildFailedException($"Không lưu được {ScenePath}.");
            }
            finally
            {
                if (replacesUntitledScene) EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                else EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static bool HasUntitledScene()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                if (string.IsNullOrEmpty(SceneManager.GetSceneAt(i).path)) return true;
            }
            return false;
        }

        private static void LogResult(BuildReport report)
        {
            var summary = report.summary;
            string message = $"[GameUp.SDK] Bản test: {summary.result}, {summary.totalErrors} lỗi, {summary.totalTime.TotalMinutes:0.0} phút — {OutputPath}";
            if (summary.result == BuildResult.Succeeded) Debug.Log(message);
            else if (summary.result == BuildResult.Unknown || summary.result == BuildResult.Cancelled)
                Debug.LogError($"{message}\nBuild bị ngắt giữa chừng, xem lỗi ngay phía trên. Không có lỗi compile thì build lại và đừng thao tác trong Unity khi đang build.");
            else Debug.LogError(message);
        }
    }
}
