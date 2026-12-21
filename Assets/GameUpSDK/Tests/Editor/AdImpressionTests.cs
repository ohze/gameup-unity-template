using System;
using System.Collections.Generic;
using GameUp.SDK.Editor.Setup;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GameUp.SDK.Tests
{
    /// <summary>Dữ liệu impression gửi lên Firebase / MMP: định dạng, giá trị hợp lệ, chống đếm trùng, không mất khi SDK chưa init.</summary>
    public class AdImpressionTests
    {
        [TestCase("Interstitial_High", AdFormatName.Interstitial)]
        [TestCase("INTER", AdFormatName.Interstitial)]
        [TestCase("rewarded_video", AdFormatName.Rewarded)]
        [TestCase("Rewarded_All", AdFormatName.Rewarded)]
        [TestCase("AppOpen_Medium", AdFormatName.AppOpen)]
        [TestCase("app_open", AdFormatName.AppOpen)]
        [TestCase("NativeBanner_iOS", AdFormatName.Native)]
        [TestCase("NativeFullscreen", AdFormatName.Native)]
        [TestCase("native_overlay", AdFormatName.Native)]
        [TestCase("MRec", AdFormatName.MRec)]
        [TestCase("BANNER", AdFormatName.Banner)]
        [TestCase(null, AdFormatName.Unknown)]
        public void Normalize_MapsEveryMediationSpelling(string raw, string expected)
        {
            Assert.AreEqual(expected, AdFormatName.Normalize(raw));
        }

        [TestCase(-1d, false)]
        [TestCase(double.NaN, false)]
        [TestCase(double.PositiveInfinity, false)]
        [TestCase(0d, true)]
        [TestCase(0.0123d, true)]
        public void HasValidRevenue_RejectsUnknownValues(double revenue, bool expected)
        {
            Assert.AreEqual(expected, new AdImpressionData { Revenue = revenue }.HasValidRevenue);
        }

        [TestCase(null, "USD")]
        [TestCase(" vnd ", "VND")]
        public void ResolvedCurrency_IsUppercaseIso(string currency, string expected)
        {
            Assert.AreEqual(expected, new AdImpressionData { Currency = currency }.ResolvedCurrency);
        }

        [TestCase(MediationProvider.Admob, "Admob", true, false)]
        [TestCase(MediationProvider.Max, "Google AdMob", true, false)]
        [TestCase(MediationProvider.Max, "Mintegral", true, true)]
        [TestCase(MediationProvider.IronSource, "Google AdMob", true, false)]
        [TestCase(MediationProvider.Admob, "Admob", false, true)]
        public void ShouldLogImpressionToFirebase_SkipsAdmobOnlyWhenLinked(MediationProvider mediation, string network, bool isLinked, bool expected)
        {
            var data = new AdImpressionData { Mediation = mediation, AdNetwork = network, Revenue = 0.01d };
            Assert.AreEqual(expected, GameUpAnalytics.ShouldLogImpressionToFirebase(data, isLinked));
        }

        private class FakeAd : BaseAdFormat
        {
            public FakeAd() : base(new AdUnitConfig(), AdUnitType.Interstitial, "Admob") { }

            public override bool IsAvailable(string where = null) => true;
            protected override void RequestAdInternal(string unitId, string where, EcpmFloor floor) { }

            public void RaisePaid(string unitId, string loadedWhere) => TrackRevenue(unitId, loadedWhere, "Interstitial_All", 0.01);
            public void ShowAt(string unitId, string where) => MarkShown(unitId, where);
        }

        [Test]
        public void Revenue_UsesPlacementWhereAdWasShown_NotWhereItWasLoaded()
        {
            var placements = new List<string>();
            Action<AdImpressionData> collect = data => placements.Add(data.InstanceName);
            var ad = new FakeAd();
            MainThreadDispatcher.ProcessQueue();
            AdsEvent.OnImpressionDataReady += collect;

            ad.RaisePaid("unit", "default");
            ad.ShowAt("unit", "end_level");
            ad.RaisePaid("unit", "default");
            MainThreadDispatcher.ProcessQueue();
            AdsEvent.OnImpressionDataReady -= collect;

            CollectionAssert.AreEqual(new[] { "default", "end_level" }, placements);
        }

        [Test]
        public void PendingActionQueue_FlushesInOrderAndSurvivesExceptions()
        {
            LogAssert.ignoreFailingMessages = true;
            var calls = new List<int>();
            var queue = new PendingActionQueue(10);
            queue.TryEnqueue(() => calls.Add(1));
            queue.TryEnqueue(() => throw new InvalidOperationException("test"));
            queue.TryEnqueue(() => calls.Add(3));

            queue.Flush();

            CollectionAssert.AreEqual(new[] { 1, 3 }, calls);
            Assert.AreEqual(0, queue.Count);
        }

        [Test]
        public void PendingActionQueue_DropsWhenFull()
        {
            var queue = new PendingActionQueue(1);
            Assert.IsTrue(queue.TryEnqueue(() => { }));
            Assert.IsFalse(queue.TryEnqueue(() => { }));
        }

        /// <summary>GADAdValue.value trên iOS đã là đơn vị tiền; nhân 0.000001 từng làm doanh thu native iOS thấp đi 1 triệu lần.</summary>
        [TestCase("NativeBannerManager.mm")]
        [TestCase("UnityiOSNativeFullScreen.mm")]
        public void IosPaidEvent_DoesNotScaleValueAsMicros(string fileName)
        {
            string source = System.IO.File.ReadAllText($"{GameUpSetupPaths.PackageRoot}/Plugins/iOS/{fileName}");
            StringAssert.DoesNotContain("0.000001", source);
            StringAssert.Contains("value.currencyCode", source);
        }

        [TestCase(MediationProvider.Admob, "admob")]
        [TestCase(MediationProvider.Max, "max")]
        [TestCase(MediationProvider.IronSource, "levelplay")]
        public void GetMediationName_IsStable(MediationProvider provider, string expected)
        {
            Assert.AreEqual(expected, AdsEvent.GetMediationName(provider));
        }

        /// <summary>Mặc định: iOS log tay (StoreKit 2 không tự thu), Android để Google tự log — tránh cả thiếu lẫn đếm đôi.</summary>
        [Test]
        public void ShouldLogPurchaseRevenueToFirebase_DefaultsToIosOnly()
        {
            var config = ScriptableObject.CreateInstance<GameUpSdkConfig>();
            try
            {
                Assert.IsTrue(GameUpAnalytics.ShouldLogPurchaseRevenueToFirebase(true, config));
                Assert.IsFalse(GameUpAnalytics.ShouldLogPurchaseRevenueToFirebase(false, config));

                config.logIapRevenueToFirebaseIOS = false;
                config.logIapRevenueToFirebaseAndroid = true;
                Assert.IsFalse(GameUpAnalytics.ShouldLogPurchaseRevenueToFirebase(true, config));
                Assert.IsTrue(GameUpAnalytics.ShouldLogPurchaseRevenueToFirebase(false, config));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(config);
            }
        }

        [TestCase("ca-app-pub-1234567890123456~1234567890", true)]
        [TestCase("ca-app-pub-1234567890123456/1234567890", false)]
        [TestCase("", false)]
        [TestCase(null, false)]
        public void IsValidAdmobAppId_RejectsAdUnitIds(string appId, bool expected)
        {
            Assert.AreEqual(expected, GameUpProjectHealthCheck.IsValidAdmobAppId(appId));
        }

        [Test]
        public void ContainsAppId_MatchesExactIdentifier()
        {
            const string json = "{\"android_client_info\": {\"package_name\": \"com.a.game\"}}";
            Assert.IsTrue(GameUpProjectHealthCheck.ContainsAppId(json, "com.a.game", false));
            Assert.IsFalse(GameUpProjectHealthCheck.ContainsAppId(json, "com.a", false));

            const string plist = "<key>BUNDLE_ID</key>\n\t<string>com.a.game</string>";
            Assert.IsTrue(GameUpProjectHealthCheck.ContainsAppId(plist, "com.a.game", true));
        }

        [Test]
        public void AppLovinPurchase_Android_CarriesGoogleReceiptAndSignature()
        {
            const string receipt = @"{""Store"":""GooglePlay"",""TransactionID"":""T1"",""Payload"":""{\""json\"":\""{data}\"",\""signature\"":\""sig==\""}""}";
            var p = AppLovinPurchaseTracker.BuildParameters(1.99, "USD", "gem_1", "GPA.1", receipt, true);

            Assert.AreEqual("1.99", p[AppLovinPurchaseTracker.ParamAmount]);
            Assert.AreEqual("{data}", p[AppLovinPurchaseTracker.ParamReceiptData]);
            Assert.AreEqual("sig==", p[AppLovinPurchaseTracker.ParamReceiptSignature]);
        }

        [TestCase(null)]
        [TestCase("ThisIsFakeReceiptData")]
        [TestCase(@"{""Store"":""fake"",""Payload"":""ThisIsFakeReceiptData""}")]
        public void AppLovinPurchase_InvalidReceipt_StillSendsAmount(string receipt)
        {
            var p = AppLovinPurchaseTracker.BuildParameters(1.99, "USD", "gem_1", "GPA.1", receipt, true);

            Assert.AreEqual("gem_1", p[AppLovinPurchaseTracker.ParamSku]);
            Assert.IsFalse(p.ContainsKey(AppLovinPurchaseTracker.ParamReceiptData));
        }

        [Test]
        public void AppLovinPurchase_IOS_UsesTransactionId() =>
            Assert.AreEqual("2000001",
                AppLovinPurchaseTracker.BuildParameters(1.99, "USD", "gem_1", "2000001", null, false)[AppLovinPurchaseTracker.ParamTransactionId]);
    }
}
