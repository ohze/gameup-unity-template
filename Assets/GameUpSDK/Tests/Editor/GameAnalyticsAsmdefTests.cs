using GameUp.SDK.Installer;
using NUnit.Framework;

namespace GameUp.SDK.Tests
{
    public class GameAnalyticsAsmdefTests
    {
        [Test]
        public void AddMediationReferences_UpgradesOldEmptyAsmdef()
        {
            const string old = @"{ ""name"": ""GameAnalyticsSDK"", ""references"": [], ""precompiledReferences"": [] }";

            string upgraded = GameAnalyticsAsmdef.AddMediationReferences(old);

            StringAssert.Contains(@"""references"": [""MaxSdk.Scripts"", ""Unity.LevelPlay""]", upgraded);
            StringAssert.Contains(@"""precompiledReferences"": []", upgraded);
        }

        [Test]
        public void AddMediationReferences_KeepsCustomReferences()
        {
            const string custom = @"{ ""references"": [""My.Assembly""] }";

            Assert.AreEqual(custom, GameAnalyticsAsmdef.AddMediationReferences(custom));
        }

        [Test]
        public void DefaultJson_AlreadyHasMediationReferences() =>
            Assert.AreEqual(GameAnalyticsAsmdef.DefaultJson, GameAnalyticsAsmdef.AddMediationReferences(GameAnalyticsAsmdef.DefaultJson));
    }
}
