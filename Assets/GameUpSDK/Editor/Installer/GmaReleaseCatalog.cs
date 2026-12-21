using System;
using System.Collections.Generic;

namespace GameUp.SDK.Installer
{
    /// <summary>
    /// Luật chọn version plugin Google Mobile Ads. Từ 11.6.0 file .unitypackage tự thêm
    /// com.unity.external-dependency-manager vào manifest, trong khi Firebase / Facebook / MAX vẫn mang EDM4U của Google
    /// trong Assets → project có hai resolver. Adapter đi kèm các bản đó cũng dần bỏ CocoaPods nên iOS mất adapter mà không báo lỗi.
    /// </summary>
    public static class GmaReleaseCatalog
    {
        public const string RegistryUrl = "https://package.openupm.com/com.google.ads.mobile";

        /// <summary>Bản đầu tiên chưa dùng chung được với bộ SDK của GameUp; nâng mốc này sau khi chuyển sang EDM của Unity.</summary>
        public static readonly Version FirstUnsupportedVersion = new Version(11, 6, 0);

        private const string ReleaseUrl = "https://github.com/googleads/googleads-mobile-unity/releases/download";

        /// <summary>Bản ổn định cao nhất dùng được (<paramref name="target"/>) và bản cao nhất hiện có (<paramref name="latest"/>).</summary>
        public static bool TryPickVersion(string registryJson, out string target, out string latest)
        {
            target = null;
            latest = null;
            var root = string.IsNullOrWhiteSpace(registryJson) ? null : SimpleJsonHelper.ParseObject(registryJson);
            if (root == null || !root.TryGetValue("versions", out var raw) || !(raw is Dictionary<string, object> versions))
                return false;

            Version bestTarget = null, bestLatest = null;
            foreach (string key in versions.Keys)
            {
                // Version.TryParse từ chối hậu tố pre-release.
                if (!Version.TryParse(key, out var version)) continue;
                if (bestLatest == null || version > bestLatest)
                {
                    bestLatest = version;
                    latest = key;
                }
                if (version < FirstUnsupportedVersion && (bestTarget == null || version > bestTarget))
                {
                    bestTarget = version;
                    target = key;
                }
            }
            return target != null;
        }

        public static string GetFileName(string version) => $"GoogleMobileAds-v{version}.unitypackage";

        public static string GetDownloadUrl(string version) => $"{ReleaseUrl}/v{version}/{GetFileName(version)}";
    }
}
