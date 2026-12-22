using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace GameUp.SDK.Tests
{
    /// <summary>Luật chọn mạng quảng cáo mà AdsManager dùng lúc Awake: mạng nào được init, theo thứ tự nào.</summary>
    public class MediationPriorityTests
    {
        private static readonly List<MediationProvider> AdmobAndMax =
            new List<MediationProvider> { MediationProvider.Admob, MediationProvider.Max };

        [Test]
        public void Waterfall_KeepsSavedOrderOfInstalledNetworks()
        {
            var saved = new[] { MediationProvider.Max, MediationProvider.Admob };

            var result = MediationPriority.Resolve(saved, AdmobAndMax, MediationMode.Waterfall);

            CollectionAssert.AreEqual(new[] { MediationProvider.Max, MediationProvider.Admob }, result);
        }

        [Test]
        public void Waterfall_AppendsNewlyInstalledNetworkAndDropsNoneDuplicatesAndUninstalled()
        {
            var saved = new[]
            {
                MediationProvider.None, MediationProvider.IronSource, MediationProvider.Admob, MediationProvider.Admob
            };

            var result = MediationPriority.Resolve(saved, AdmobAndMax, MediationMode.Waterfall);

            CollectionAssert.AreEqual(new[] { MediationProvider.Admob, MediationProvider.Max }, result);
        }

        [Test]
        public void Single_KeepsOnlyTheFirstNetwork()
        {
            var saved = new[] { MediationProvider.Max, MediationProvider.Admob };

            var result = MediationPriority.Resolve(saved, AdmobAndMax, MediationMode.Single);

            CollectionAssert.AreEqual(new[] { MediationProvider.Max }, result);
        }

        [Test]
        public void Single_SkipsChosenNetworkWhoseSdkWasRemoved()
        {
            var saved = new[] { MediationProvider.IronSource, MediationProvider.Max, MediationProvider.Admob };

            var result = MediationPriority.Resolve(saved, AdmobAndMax, MediationMode.Single);

            CollectionAssert.AreEqual(new[] { MediationProvider.Max }, result);
        }

        [Test]
        public void Single_WithEmptySavedList_UsesFirstInstalledNetwork()
        {
            var result = MediationPriority.Resolve(null, AdmobAndMax, MediationMode.Single);

            CollectionAssert.AreEqual(new[] { MediationProvider.Admob }, result);
        }

        [Test]
        public void Single_WithNoNetworkInstalled_ReturnsEmpty()
        {
            var result = MediationPriority.Resolve(AdmobAndMax, new List<MediationProvider>(), MediationMode.Single);

            Assert.IsEmpty(result);
        }

        [Test]
        public void Single_KeepingAdmobNative_AddsAdmobAfterTheChosenNetwork()
        {
            var installed = new List<MediationProvider>
                { MediationProvider.Admob, MediationProvider.Max, MediationProvider.IronSource };
            var saved = new[] { MediationProvider.Max, MediationProvider.IronSource, MediationProvider.Admob };

            var result = MediationPriority.Resolve(saved, installed, MediationMode.Single, true);

            CollectionAssert.AreEqual(new[] { MediationProvider.Max, MediationProvider.Admob }, result);
        }

        [Test]
        public void Single_KeepingAdmobNative_ChangesNothingWhenAdmobIsChosenOrNotInstalled()
        {
            CollectionAssert.AreEqual(new[] { MediationProvider.Admob },
                MediationPriority.Resolve(AdmobAndMax, AdmobAndMax, MediationMode.Single, true));
            CollectionAssert.AreEqual(new[] { MediationProvider.Max },
                MediationPriority.Resolve(null, new List<MediationProvider> { MediationProvider.Max }, MediationMode.Single, true));
        }

        [Test]
        public void NewConfigAsset_DefaultsToWaterfall_SoExistingProjectsKeepTheirBehaviour()
        {
            var config = UnityEngine.ScriptableObject.CreateInstance<GameUpAdsConfig>();
            try
            {
                Assert.AreEqual(MediationMode.Waterfall, config.mediationMode);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void KeepAdmobNative_AdmobBannerWithoutId_ReportsUnavailableInsteadOfThrowing()
        {
            var config = ScriptableObject.CreateInstance<GameUpAdsConfig>();
            try
            {
                config.mediationMode = MediationMode.Single;
                config.keepAdmobNative = true;
                config.mediationPriority = new List<MediationProvider> { MediationProvider.Max, MediationProvider.Admob };

                // AdsManager.ShowBanner hỏi IsAvailable của mọi mạng, gồm AdMob đang chỉ phục vụ native.
                var banner = new AdmobBannerDispatcher(config.GetActiveAdmobUnits(AdmobAndMax).banner);

                Assert.IsFalse(banner.IsAvailable("main"));
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }
    }
}
