using System.Collections.Generic;
using GameUp.SDK.Installer;
using NUnit.Framework;

namespace GameUp.SDK.Tests
{
    public class MaxAdapterCatalogTests
    {
        private const string Registry = @"{""versions"":{
            ""7070100.0.0"":{""unity"":""2019.2""},
            ""7080000.0.0"":{""unity"":""2019.2""},
            ""7080100.0.0"":{""unity"":""2021.3""},
            ""7090000.0.0-beta"":{""unity"":""2019.2""}}}";

        [TestCase("7080100.0.0", "7.8.1.0")]
        [TestCase("805000600.0.0", "8.5.0.6.0")]
        [TestCase("802000000.0.0", "8.2.0.0.0")]
        [TestCase("17023100.0.0", "17.2.31.0")]
        [TestCase("24090000.0.0", "24.9.0.0")]
        [TestCase("1.2.3", "1.2.3")]
        public void DecodeVersion_ReturnsAdapterVersion(string upm, string expected) =>
            Assert.AreEqual(expected, MaxAdapterCatalog.DecodeVersion(upm));

        [Test]
        public void PickVersion_ReturnsNewestStable() =>
            Assert.AreEqual("7080100.0.0", MaxAdapterCatalog.PickVersion(Registry, null, true));

        [Test]
        public void PickVersion_SkipsSwiftPackageOnly_WhenProjectUsesPods() =>
            Assert.AreEqual("7080000.0.0", MaxAdapterCatalog.PickVersion(Registry, null, false));

        [Test]
        public void PickVersion_MatchesNativeSdkPinnedByAdMob() =>
            Assert.AreEqual("7070100.0.0", MaxAdapterCatalog.PickVersion(Registry, "7.7.1", true));

        [Test]
        public void PickVersion_ReturnsNull_WhenNoAdapterMatchesNativeSdk() =>
            Assert.IsNull(MaxAdapterCatalog.PickVersion(Registry, "7.7.10", true));

        [Test]
        public void FindDependencyVersion_ReadsMaxAndAdMobFormats()
        {
            const string max = @"<androidPackage spec=""com.applovin.mediation:vungle-adapter:[7.7.1.0]""></androidPackage>";
            const string gma = @"<iosPod name=""Google-Mobile-Ads-SDK"" version=""~> 12.14"">";
            Assert.AreEqual("7.7.1.0", MaxAdapterCatalog.FindDependencyVersion(max, false, string.Empty));
            Assert.AreEqual("12.14", MaxAdapterCatalog.FindDependencyVersion(gma, true, "Google-Mobile-Ads-SDK"));
            Assert.IsNull(MaxAdapterCatalog.FindDependencyVersion(gma, false, string.Empty));
        }

        [TestCase("8.7.1", true)]
        [TestCase("9.7.1", false)]
        [TestCase(null, true)]
        public void SupportsCocoaPods_UntilVersion9(string plugin, bool expected) =>
            Assert.AreEqual(expected, MaxAdapterCatalog.SupportsCocoaPods(plugin));

        [Test]
        public void ApplyToManifest_AddsRegistryOnce_AndKeepsOtherDependencies()
        {
            const string manifest = @"{""dependencies"":{""com.unity.timeline"":""1.8.12""}}";
            const string id = "com.applovin.mediation.adapters.vungle.android";
            var install = new Dictionary<string, string> { [id] = "7070100.0.0" };

            string once = MaxAdapterCatalog.ApplyToManifest(manifest, install, new string[0]);
            string twice = MaxAdapterCatalog.ApplyToManifest(once, install, new string[0]);

            Assert.AreEqual(once, twice);
            StringAssert.Contains("com.unity.timeline", once);
            StringAssert.Contains(MaxAdapterCatalog.RegistryUrl, once);
            Assert.AreEqual("7070100.0.0", MaxAdapterCatalog.ReadManifestAdapters(once)[id]);

            string removed = MaxAdapterCatalog.ApplyToManifest(once, new Dictionary<string, string>(), new[] { id });
            Assert.IsEmpty(MaxAdapterCatalog.ReadManifestAdapters(removed));
            StringAssert.Contains("com.unity.timeline", removed);
        }
    }
}
