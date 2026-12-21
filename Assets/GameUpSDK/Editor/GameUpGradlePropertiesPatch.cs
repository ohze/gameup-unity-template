using System.IO;
using UnityEditor.Android;

namespace GameUp.SDK.Editor
{
    /// <summary>
    /// Android Gradle Plugin 9 (Unity 6.3+) bắt mỗi thư viện có namespace riêng, còn af-android-sdk và purchase-connector của AppsFlyer
    /// cùng dùng <c>com.appsflyer</c> (tới bản 2.3.0 vẫn vậy) nên build hỏng ở bước gộp manifest. Trả cờ về mặc định của AGP 8.
    /// </summary>
    public class GameUpGradlePropertiesPatch : IPostGenerateGradleAndroidProject
    {
        private const string UniquePackageNames = "android.uniquePackageNames";
        private const string ConflictingLibrary = "com.appsflyer:purchase-connector";

        public int callbackOrder => 100;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string buildFile = Path.Combine(path, "build.gradle");
            string propertiesFile = Path.Combine(path, "..", "gradle.properties");
            if (!File.Exists(buildFile) || !File.Exists(propertiesFile)) return;

            string properties = File.ReadAllText(propertiesFile);
            string patched = AllowSharedNamespace(properties, File.ReadAllText(buildFile));
            if (patched != properties) File.WriteAllText(propertiesFile, patched);
        }

        /// <summary>Project tự khai báo cờ thì giữ nguyên.</summary>
        public static string AllowSharedNamespace(string properties, string buildGradle)
        {
            if (!buildGradle.Contains(ConflictingLibrary) || properties.Contains(UniquePackageNames)) return properties;
            return $"{properties.TrimEnd()}\n{UniquePackageNames}=false\n";
        }
    }
}
