using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace GameUp.SDK.Installer
{
    /// <summary>
    /// Bộ adapter mặc định của AppLovin MAX và luật chọn version. Adapter lấy từ UPM registry chính thức của AppLovin;
    /// mỗi package chỉ chứa một Dependencies.xml nên dùng được cả khi plugin MAX nằm trong Assets.
    /// Bản thân AppLovin không có ở đây vì đi kèm sẵn trong plugin.
    /// </summary>
    public static class MaxAdapterCatalog
    {
        public const string RegistryName = "AppLovin MAX Unity";
        public const string RegistryUrl = "https://unity.packages.applovin.com/";
        public const string PackagePrefix = "com.applovin.mediation.adapters.";

        /// <summary>Từ plugin 9.x AppLovin bỏ CocoaPods, chỉ còn Swift Package — GMA / LevelPlay trong project vẫn dùng pod.</summary>
        public const int FirstSwiftPackageOnlyMajor = 9;

        private const string PluginSourcePath = "Assets/MaxSdk/Scripts/MaxSdk.cs";
        private const string GmaDependenciesPath = "Assets/GoogleMobileAds/Editor/GoogleMobileAdsDependencies.xml";
        private const string AdMobMediationRoot = "Assets/GoogleMobileAds/Mediation";
        private const string MaxMediationRoot = "Assets/MaxSdk/Mediation";

        /// <summary>Adapter iOS build cho Unity từ mốc này trở lên chỉ phát hành dạng Swift Package (pod không tồn tại).</summary>
        private static readonly Version SwiftPackageOnlyUnity = new Version(2021, 3);

        private static readonly string[] RegistryScopes =
        {
            "com.applovin.mediation.ads", "com.applovin.mediation.adapters", "com.applovin.mediation.dsp"
        };

        private static readonly Regex PluginVersionRegex =
            new Regex("_version\\s*=\\s*\"(?<ver>\\d+(?:\\.\\d+)+)\"", RegexOptions.Compiled);

        private static readonly Regex AndroidSpecRegex =
            new Regex("<androidPackage\\s+spec=\"(?<id>[^\"]+):\\[?(?<ver>\\d+(?:\\.\\d+)+)\\]?\"", RegexOptions.Compiled);

        private static readonly Regex PodRegex =
            new Regex("<iosPod\\s+name=\"(?<id>[^\"]+)\"\\s+version=\"[^\"\\d]*(?<ver>\\d+(?:\\.\\d+)+)\"", RegexOptions.Compiled);

        public static readonly IReadOnlyList<MaxAdapterNetwork> DefaultNetworks = new[]
        {
            new MaxAdapterNetwork("AdMob (Google bidding)", "google", "Google", null),
            new MaxAdapterNetwork("BIGO Ads", "bigoads", "BigoAds", null),
            new MaxAdapterNetwork("InMobi", "inmobi", "InMobi", "InMobi"),
            new MaxAdapterNetwork("Liftoff Monetize", "vungle", "Vungle", "LiftoffMonetize"),
            new MaxAdapterNetwork("Meta Audience Network", "facebook", "Facebook", "Meta"),
            new MaxAdapterNetwork("Mintegral", "mintegral", "Mintegral", "Mintegral"),
            new MaxAdapterNetwork("Moloco", "moloco", "Moloco", "Moloco"),
            new MaxAdapterNetwork("Pangle", "bytedance", "ByteDance", "Pangle"),
            new MaxAdapterNetwork("Unity Ads", "unityads", "UnityAds", "UnityAds"),
        };

        // ─── Version ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Registry nén version adapter vào số major, mỗi thành phần hai chữ số tính từ phải:
        /// 7080100.0.0 → 7.8.1.0, 805000600.0.0 → 8.5.0.6.0.
        /// </summary>
        public static string DecodeVersion(string upmVersion)
        {
            if (string.IsNullOrEmpty(upmVersion)) return upmVersion;

            string major = upmVersion.Split('.')[0];
            if (major.Length < 5 || !major.All(char.IsDigit)) return upmVersion;

            var parts = new List<string>();
            for (int end = major.Length; end > 0; end -= 2)
            {
                int start = Math.Max(0, end - 2);
                parts.Insert(0, int.Parse(major.Substring(start, end - start), CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture));
            }
            return string.Join(".", parts);
        }

        /// <summary>
        /// Bản mới nhất hợp lệ trong metadata registry, null nếu không có.
        /// </summary>
        /// <param name="nativePrefix">Chỉ nhận adapter dùng đúng native SDK này (vd 24.9.0); null = không ràng buộc.</param>
        /// <param name="allowSwiftPackageOnly">false = bỏ các bản iOS không còn CocoaPods.</param>
        public static string PickVersion(string registryJson, string nativePrefix, bool allowSwiftPackageOnly)
        {
            var root = SimpleJsonHelper.ParseObject(registryJson);
            if (root == null || !root.TryGetValue("versions", out var raw) || !(raw is Dictionary<string, object> versions))
                return null;

            string best = null;
            Version bestVersion = null;
            foreach (var entry in versions)
            {
                // Version.TryParse từ chối hậu tố pre-release.
                if (!Version.TryParse(entry.Key, out var version)) continue;
                if (bestVersion != null && version <= bestVersion) continue;
                if (!allowSwiftPackageOnly && RequiresSwiftPackage(entry.Value as Dictionary<string, object>)) continue;
                if (!MatchesPrefix(DecodeVersion(entry.Key), nativePrefix)) continue;

                best = entry.Key;
                bestVersion = version;
            }
            return best;
        }

        private static bool RequiresSwiftPackage(Dictionary<string, object> meta) =>
            meta != null && meta.TryGetValue("unity", out var unity)
                         && Version.TryParse(unity?.ToString() ?? string.Empty, out var version)
                         && version >= SwiftPackageOnlyUnity;

        private static bool MatchesPrefix(string version, string prefix) =>
            string.IsNullOrEmpty(prefix) || version == prefix || version.StartsWith($"{prefix}.", StringComparison.Ordinal);

        // ─── Đọc trạng thái project ──────────────────────────────────────────────

        /// <summary>Version plugin MAX trong Assets, null nếu chưa cài ở đó.</summary>
        public static string ReadPluginVersion()
        {
            if (!File.Exists(PluginSourcePath)) return null;
            var match = PluginVersionRegex.Match(File.ReadAllText(PluginSourcePath));
            return match.Success ? match.Groups["ver"].Value : null;
        }

        public static bool SupportsCocoaPods(string pluginVersion) =>
            !Version.TryParse(pluginVersion ?? string.Empty, out var version) || version.Major < FirstSwiftPackageOnlyMajor;

        /// <summary>
        /// Native SDK mà AdMob trong project đã ghim cho mạng này. Adapter MAX ghim cứng version native, nên hai bên lệch nhau
        /// là Gradle / CocoaPods không resolve được hoặc lấy bản một adapter chưa được chứng nhận.
        /// </summary>
        public static string ReadAdMobNativePrefix(MaxAdapterNetwork network, bool isIOS)
        {
            if (network.Key == "google")
            {
                return File.Exists(GmaDependenciesPath)
                    ? FindDependencyVersion(File.ReadAllText(GmaDependenciesPath), isIOS,
                        isIOS ? "Google-Mobile-Ads-SDK" : "com.google.android.gms:play-services-ads")
                    : null;
            }

            if (network.AdMobFolder == null) return null;
            string directory = $"{AdMobMediationRoot}/{network.AdMobFolder}/Editor";
            if (!Directory.Exists(directory)) return null;

            foreach (string path in Directory.GetFiles(directory, "*Dependencies.xml"))
            {
                string adapterVersion = FindDependencyVersion(File.ReadAllText(path), isIOS,
                    isIOS ? "GoogleMobileAdsMediation" : "com.google.ads.mediation:");
                // Version adapter = version native SDK + một số bản vá adapter ở cuối.
                if (adapterVersion != null) return adapterVersion.Substring(0, adapterVersion.LastIndexOf('.'));
            }
            return null;
        }

        /// <summary>Version (đã giải mã) của dependency đầu tiên có id bắt đầu bằng <paramref name="idPrefix"/>.</summary>
        public static string FindDependencyVersion(string dependenciesXml, bool isIOS, string idPrefix)
        {
            foreach (Match match in (isIOS ? PodRegex : AndroidSpecRegex).Matches(dependenciesXml))
            {
                if (match.Groups["id"].Value.StartsWith(idPrefix, StringComparison.Ordinal))
                    return match.Groups["ver"].Value;
            }
            return null;
        }

        /// <summary>Version adapter cài kiểu cũ vào Assets/MaxSdk/Mediation (qua Integration Manager), null nếu không có.</summary>
        public static string ReadAssetsVersion(MaxAdapterNetwork network, bool isIOS)
        {
            string path = $"{MaxMediationRoot}/{network.Directory}/Editor/Dependencies.xml";
            return File.Exists(path) ? FindDependencyVersion(File.ReadAllText(path), isIOS, string.Empty) : null;
        }

        /// <summary>Các adapter MAX khai báo trong manifest: package id → version UPM.</summary>
        public static Dictionary<string, string> ReadManifestAdapters(string manifestJson)
        {
            var result = new Dictionary<string, string>();
            var manifest = SimpleJsonHelper.ParseObject(manifestJson);
            if (manifest == null || !manifest.TryGetValue("dependencies", out var raw) || !(raw is Dictionary<string, object> dependencies))
                return result;

            foreach (var entry in dependencies)
            {
                if (entry.Key.StartsWith(PackagePrefix, StringComparison.Ordinal)) result[entry.Key] = entry.Value?.ToString();
            }
            return result;
        }

        /// <summary>Các mạng mặc định chưa có adapter cho nền tảng này.</summary>
        public static List<string> FindMissingNetworks(string manifestJson, bool isIOS)
        {
            var installed = ReadManifestAdapters(manifestJson);
            return DefaultNetworks
                .Where(n => !installed.ContainsKey(n.GetPackageId(isIOS)) && ReadAssetsVersion(n, isIOS) == null)
                .Select(n => n.DisplayName)
                .ToList();
        }

        // ─── Sửa manifest ────────────────────────────────────────────────────────

        /// <summary>Trả về manifest đã thêm/đổi version/gỡ adapter, kèm scoped registry của AppLovin khi có adapter được thêm.</summary>
        public static string ApplyToManifest(string manifestJson, IReadOnlyDictionary<string, string> install, IEnumerable<string> remove)
        {
            var manifest = SimpleJsonHelper.ParseObject(manifestJson);
            if (!manifest.TryGetValue("dependencies", out var raw) || !(raw is Dictionary<string, object> dependencies))
            {
                dependencies = new Dictionary<string, object>();
                manifest["dependencies"] = dependencies;
            }

            foreach (string packageId in remove) dependencies.Remove(packageId);
            foreach (var entry in install) dependencies[entry.Key] = entry.Value;
            if (install.Count > 0) EnsureRegistry(manifest);

            return SimpleJsonHelper.Serialize(manifest);
        }

        private static void EnsureRegistry(Dictionary<string, object> manifest)
        {
            if (!manifest.TryGetValue("scopedRegistries", out var raw) || !(raw is List<object> registries))
            {
                registries = new List<object>();
                manifest["scopedRegistries"] = registries;
            }

            var registry = registries.OfType<Dictionary<string, object>>().FirstOrDefault(IsAppLovinRegistry);
            if (registry == null)
            {
                registry = new Dictionary<string, object> { ["name"] = RegistryName, ["url"] = RegistryUrl };
                registries.Add(registry);
            }

            if (!registry.TryGetValue("scopes", out var rawScopes) || !(rawScopes is List<object> scopes))
            {
                scopes = new List<object>();
                registry["scopes"] = scopes;
            }

            foreach (string scope in RegistryScopes)
            {
                if (!scopes.Contains(scope)) scopes.Add(scope);
            }
        }

        private static bool IsAppLovinRegistry(Dictionary<string, object> registry) =>
            registry.TryGetValue("url", out var url)
            && string.Equals(url?.ToString().TrimEnd('/'), RegistryUrl.TrimEnd('/'), StringComparison.OrdinalIgnoreCase);
    }
}
