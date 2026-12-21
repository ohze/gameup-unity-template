using GameUp.SDK.Editor;
using NUnit.Framework;

namespace GameUp.SDK.Tests
{
    public class GameUpGradlePropertiesPatchTests
    {
        private const string AppsFlyerGradle = "implementation 'com.appsflyer:purchase-connector:2.2.0'";

        [Test]
        public void AllowSharedNamespace_AddsFlag_WhenPurchaseConnectorIsUsed() =>
            Assert.AreEqual("android.useAndroidX=true\nandroid.uniquePackageNames=false\n",
                GameUpGradlePropertiesPatch.AllowSharedNamespace("android.useAndroidX=true\n", AppsFlyerGradle));

        [TestCase("android.useAndroidX=true\n", "implementation 'com.adjust.sdk:adjust-android:5.8.0'")]
        [TestCase("android.uniquePackageNames=true\n", AppsFlyerGradle)]
        public void AllowSharedNamespace_KeepsProperties_WhenNotNeededOrAlreadySet(string properties, string buildGradle) =>
            Assert.AreEqual(properties, GameUpGradlePropertiesPatch.AllowSharedNamespace(properties, buildGradle));
    }
}
