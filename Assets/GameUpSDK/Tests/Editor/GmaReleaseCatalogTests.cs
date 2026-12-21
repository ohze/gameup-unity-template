using GameUp.SDK.Installer;
using NUnit.Framework;

namespace GameUp.SDK.Tests
{
    public class GmaReleaseCatalogTests
    {
        [Test]
        public void TryPickVersion_StopsBeforeUnityEdmReleases_ButReportsLatest()
        {
            const string json = @"{""versions"":{""10.7.0"":{},""11.7.0"":{},""11.5.0"":{},""11.6.0"":{},""11.4.0"":{},""11.5.1-preview"":{}}}";

            Assert.IsTrue(GmaReleaseCatalog.TryPickVersion(json, out string target, out string latest));
            Assert.AreEqual("11.5.0", target);
            Assert.AreEqual("11.7.0", latest);
        }

        [TestCase("")]
        [TestCase(@"{""error"":""not found""}")]
        [TestCase(@"{""versions"":{""12.0.0"":{}}}")]
        public void TryPickVersion_ReturnsFalse_WhenNothingUsable(string json) =>
            Assert.IsFalse(GmaReleaseCatalog.TryPickVersion(json, out _, out _));

        [Test]
        public void GetDownloadUrl_PointsToGoogleRelease() =>
            StringAssert.EndsWith("/v11.5.0/GoogleMobileAds-v11.5.0.unitypackage", GmaReleaseCatalog.GetDownloadUrl("11.5.0"));
    }
}
