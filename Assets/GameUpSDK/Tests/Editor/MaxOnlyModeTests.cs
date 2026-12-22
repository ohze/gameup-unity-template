using System.Collections.Generic;
using GameUp.SDK.Installer;
using NUnit.Framework;
using UnityEngine;

namespace GameUp.SDK.Tests
{
    /// <summary>Khi nào coi là "chỉ dùng MAX" — điều kiện để yêu cầu gỡ adapter AdMob và bỏ adapter bắt buộc khỏi "Cài tất cả".</summary>
    public class MaxOnlyModeTests
    {
        private static readonly List<MediationProvider> AdmobAndMax =
            new List<MediationProvider> { MediationProvider.Admob, MediationProvider.Max };

        private GameUpAdsConfig _config;

        [SetUp]
        public void CreateConfig() => _config = ScriptableObject.CreateInstance<GameUpAdsConfig>();

        [TearDown]
        public void DestroyConfig() => Object.DestroyImmediate(_config);

        [Test]
        public void SingleWithMaxFirst_IsMaxOnly()
        {
            Configure(MediationMode.Single, MediationProvider.Max, MediationProvider.Admob);

            Assert.IsTrue(GameUpDependenciesWindow.IsMaxOnly(_config, AdmobAndMax));
        }

        [Test]
        public void SingleWithAdmobFirst_IsNotMaxOnly()
        {
            Configure(MediationMode.Single, MediationProvider.Admob, MediationProvider.Max);

            Assert.IsFalse(GameUpDependenciesWindow.IsMaxOnly(_config, AdmobAndMax));
        }

        [Test]
        public void WaterfallWithMaxFirst_IsNotMaxOnly_BecauseAdmobStillServesAds()
        {
            Configure(MediationMode.Waterfall, MediationProvider.Max, MediationProvider.Admob);

            Assert.IsFalse(GameUpDependenciesWindow.IsMaxOnly(_config, AdmobAndMax));
        }

        [Test]
        public void SingleWithMaxChosenButMaxSdkRemoved_IsNotMaxOnly()
        {
            Configure(MediationMode.Single, MediationProvider.Max, MediationProvider.Admob);

            Assert.IsFalse(GameUpDependenciesWindow.IsMaxOnly(_config,
                new List<MediationProvider> { MediationProvider.Admob }));
        }

        [Test]
        public void MissingConfig_IsNotMaxOnly()
        {
            Assert.IsFalse(GameUpDependenciesWindow.IsMaxOnly(null, AdmobAndMax));
        }

        private void Configure(MediationMode mode, params MediationProvider[] priority)
        {
            _config.mediationMode = mode;
            _config.mediationPriority = new List<MediationProvider>(priority);
        }
    }
}
