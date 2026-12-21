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
            "Assets/Plugins/Android/mainTemplate.gradle.backup",
            "Assets/Plugins/Android/FirebaseCrashlytics.androidlib"
        };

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

            // Ghi xuống đĩa trước khi sao lưu, nếu không bản khôi phục sẽ thiếu thay đổi chưa lưu của dev.
            AssetDatabase.SaveAssets();
            var backups = ReadFiles(GameUpSetupPaths.AdsConfigAssetPath, GameUpSetupPaths.SdkConfigAssetPath, GameUpSetupPaths.PathGoogleMobileAdsSettings,
                "Assets/Plugins/Android/mainTemplate.gradle", "Assets/Plugins/Android/settingsTemplate.gradle",
                "Assets/Plugins/Android/gradleTemplate.properties", "ProjectSettings/AndroidResolverDependencies.xml");
            var missingPaths = Array.FindAll(GeneratedPaths, path => !File.Exists(path) && !Directory.Exists(path));
            var architectures = PlayerSettings.Android.targetArchitectures;
            var backend = PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android);
            bool isAppBundle = EditorUserBuildSettings.buildAppBundle;

            try
            {
                // Cấu hình giống bản phát hành: IL2CPP + ARM64 mới lộ lỗi code stripping / thiếu thư viện native.
                SetBackend(ScriptingImplementation.IL2CPP);
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
                EditorUserBuildSettings.buildAppBundle = false;
                ApplyTestIds();
                ResolveAndroidDependencies();
                CreateTestScene();

                Directory.CreateDirectory(Path.GetDirectoryName(OutputPath));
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
                AssetDatabase.DeleteAsset(SceneFolder);
                foreach (string path in missingPaths) AssetDatabase.DeleteAsset(path);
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
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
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
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static void LogResult(BuildReport report)
        {
            var summary = report.summary;
            string message = $"[GameUp.SDK] Bản test: {summary.result}, {summary.totalErrors} lỗi, {summary.totalTime.TotalMinutes:0.0} phút — {OutputPath}";
            if (summary.result == BuildResult.Succeeded) Debug.Log(message);
            else Debug.LogError(message);
        }
    }
}
