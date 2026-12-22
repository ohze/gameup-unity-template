using System.Collections;
using System.Reflection;
using GameUp.SDK.Installer;
using NUnit.Framework;

namespace GameUp.SDK.Tests
{
    /// <summary>
    /// Thư mục adapter AdMob trong danh mục phải trùng (cả hoa thường) với thư mục trong .unitypackage của Google:
    /// lệch là installer coi adapter chưa cài, nên không cập nhật và không gỡ được.
    /// </summary>
    public class AdMobAdapterCatalogTests
    {
        private const BindingFlags AnyMember =
            BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        [TestCase("dtexchange", "DTExchange")]
        [TestCase("imobile", "IMobile")]
        [TestCase("ironsource", "IronSource")]
        [TestCase("liftoffmonetize", "LiftoffMonetize")]
        [TestCase("metaaudiencenetwork", "MetaAudienceNetwork")]
        [TestCase("mintegral", "Mintegral")]
        [TestCase("pangle", "Pangle")]
        [TestCase("unity", "UnityAds")]
        public void InstalledAssetPath_MatchesFolderShippedByGoogle(string packageSuffix, string folder)
        {
            Assert.AreEqual($"Assets/GoogleMobileAds/Mediation/{folder}",
                FindInstalledAssetPath($"com.google.ads.mobile.mediation.{packageSuffix}"));
        }

        private static string FindInstalledAssetPath(string packageId)
        {
            var catalog = (IEnumerable)typeof(GameUpDependenciesWindow).GetField("s_packages", AnyMember).GetValue(null);
            foreach (object package in catalog)
            {
                if ((string)ReadField(package, "OpenUpmPackageId") == packageId)
                    return (string)ReadField(package, "InstalledAssetPath");
            }
            return null;
        }

        private static object ReadField(object target, string name) => target.GetType().GetField(name, AnyMember).GetValue(target);
    }
}
