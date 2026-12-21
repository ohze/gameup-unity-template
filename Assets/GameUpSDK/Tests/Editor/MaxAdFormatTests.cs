#if MAXSDK_DEPENDENCIES_INSTALLED
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GameUp.SDK.Tests
{
    /// <summary>Vòng đời load/show fullscreen của MAX, chạy với SDK giả (không gọi MaxSdk).</summary>
    public class MaxAdFormatTests
    {
        private const string UnitId = "unit_test";
        private const string Where = "end_level";

        private class FakeMaxAd : MaxAdFormat
        {
            public readonly List<string> Loads = new List<string>();
            public bool IsReady;

            public FakeMaxAd(AdUnitConfig config) : base(config, AdUnitType.Interstitial) { }

            public override void Dispose() { }
            protected override bool IsUnitReady(string unitId) => IsReady;
            protected override void LoadUnit(string unitId) => Loads.Add(unitId);
            protected override void ShowUnit(string unitId, string where) => IsReady = false;

            public void RaiseLoaded()
            {
                IsReady = true;
                HandleLoaded(UnitId, CreateInfo(0));
            }

            public void RaiseHidden() => HandleHidden(UnitId, CreateInfo(0));
            public void RaiseDisplayFailed() =>
                HandleDisplayFailed(UnitId, new MaxSdkBase.ErrorInfo(new Dictionary<string, object>()), CreateInfo(0));
            public void RaiseRevenue(double revenue) => TrackMaxRevenue(UnitId, CreateInfo(revenue), "Interstitial");

            private static MaxSdkBase.AdInfo CreateInfo(double revenue) => new MaxSdkBase.AdInfo(new Dictionary<string, object>
            {
                { "adUnitId", UnitId }, { "networkName", "Fake" }, { "networkPlacement", "internal_123" },
                { "placement", Where }, { "revenue", revenue }
            });
        }

        private FakeMaxAd _ad;
        private int _successCount;
        private int _failCount;
        private readonly List<AdImpressionData> _impressions = new List<AdImpressionData>();

        [SetUp]
        public void SetUp()
        {
            MainThreadDispatcher.ProcessQueue();
            _successCount = 0;
            _failCount = 0;
            _impressions.Clear();
            _ad = new FakeMaxAd(new AdUnitConfig { defaultIdAndroid_All = UnitId, defaultIdIOS_All = UnitId });
            AdsEvent.OnImpressionDataReady += _impressions.Add;
        }

        [TearDown]
        public void TearDown() => AdsEvent.OnImpressionDataReady -= _impressions.Add;

        private void OnSuccess() => _successCount++;
        private void OnFail() => _failCount++;

        private void LoadAndShow(Action onSuccess)
        {
            _ad.Load(Where);
            _ad.RaiseLoaded();
            _ad.Show(Where, onSuccess, OnFail);
        }

        [Test]
        public void Load_ListenerThrows_StillSendsRequest()
        {
            _ad.OnAdRequested += _ => throw new InvalidOperationException("analytics broken");
            LogAssert.Expect(LogType.Error, new Regex("analytics broken"));
            LogAssert.Expect(LogType.Exception, new Regex("analytics broken"));

            _ad.Load(Where);

            CollectionAssert.AreEqual(new[] { UnitId }, _ad.Loads);
        }

        [Test]
        public void Load_WhileInFlight_SendsOneRequest()
        {
            _ad.Load(Where);
            _ad.Load(Where);
            Assert.AreEqual(1, _ad.Loads.Count);
        }

        [Test]
        public void Load_RaisesRequestedOncePerRequest()
        {
            var requested = new List<string>();
            _ad.OnAdRequested += requested.Add;
            _ad.Load(Where);
            _ad.Load(Where);
            CollectionAssert.AreEqual(new[] { Where }, requested);
        }

        [Test]
        public void Hidden_ReloadsAndReportsSuccessOnce()
        {
            LoadAndShow(OnSuccess);
            _ad.RaiseHidden();
            _ad.RaiseHidden();
            MainThreadDispatcher.ProcessQueue();

            Assert.AreEqual(1, _successCount);
            Assert.AreEqual(0, _failCount);
            Assert.AreEqual(2, _ad.Loads.Count);
        }

        [Test]
        public void DisplayFailed_ReloadsAndReportsFail()
        {
            LoadAndShow(OnSuccess);
            _ad.RaiseDisplayFailed();
            MainThreadDispatcher.ProcessQueue();

            Assert.AreEqual(0, _successCount);
            Assert.AreEqual(1, _failCount);
            Assert.AreEqual(2, _ad.Loads.Count);
        }

        [Test]
        public void Show_WhenNotReady_FailsAndLoads()
        {
            _ad.Show(Where, OnSuccess, OnFail);
            Assert.AreEqual(1, _failCount);
            Assert.AreEqual(1, _ad.Loads.Count);
        }

        [Test]
        public void Revenue_UsesGamePlacement_AndSkipsUnknownValue()
        {
            _ad.RaiseRevenue(-1);
            _ad.RaiseRevenue(0.01);
            MainThreadDispatcher.ProcessQueue();

            Assert.AreEqual(1, _impressions.Count);
            Assert.AreEqual(Where, _impressions[0].InstanceName);
            Assert.AreEqual(0.01, _impressions[0].Revenue);
        }
    }
}
#endif
