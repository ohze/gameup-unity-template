using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace GameUp.SDK.Installer
{
    /// <summary>
    /// Chế độ <see cref="MediationMode.Single"/> với MAX: AdMob không init nên adapter mediation của AdMob không bao giờ
    /// được gọi, chỉ làm build nặng thêm. Plugin Google Mobile Ads vẫn phải giữ (UMP hiện CMP/GDPR, adapter Google của MAX
    /// cũng cần native SDK của nó).
    /// </summary>
    public partial class GameUpDependenciesWindow
    {
        private const string AndroidResolveMenuPath = "Assets/External Dependency Manager/Android Resolver/Resolve";

        /// <summary>MAX là mạng duy nhất phục vụ ad theo config và các SDK đang cài (giữ AdMob cho native thì không tính).</summary>
        public static bool IsMaxOnly(GameUpAdsConfig config, IList<MediationProvider> installed)
        {
            if (config == null || config.mediationMode != MediationMode.Single) return false;

            var active = MediationPriority.Resolve(config.mediationPriority, installed, MediationMode.Single, config.keepAdmobNative);
            return active.Count == 1 && active[0] == MediationProvider.Max;
        }

        public static bool IsMaxOnly() =>
            IsMaxOnly(GameUpAdsConfig.Instance, MediationPriority.GetInstalledProviders());

        /// <summary>Tên các adapter mediation của AdMob đang có trong project.</summary>
        public static List<string> GetInstalledAdMobAdapterNames() =>
            GetAdMobMediationAdapters().Where(HasInstalledAssetPath).Select(p => p.DisplayName).ToList();

        /// <summary>Hỏi xác nhận rồi xoá mọi adapter mediation của AdMob; plugin Google Mobile Ads giữ nguyên.</summary>
        public static void ConfirmAndRemoveAllAdMobAdapters()
        {
            var adapters = GetAdMobMediationAdapters().Where(HasInstalledAssetPath).ToList();
            if (adapters.Count == 0)
            {
                EditorUtility.DisplayDialog("GameUp SDK — Gỡ adapter AdMob", "Project không còn adapter mediation nào của AdMob.", "OK");
                return;
            }

            string list = string.Join("\n• ", adapters.Select(p => p.InstalledAssetPath));
            if (!EditorUtility.DisplayDialog(
                    "GameUp SDK — Gỡ adapter AdMob",
                    $"Đang chỉ dùng MAX nên {adapters.Count} adapter mediation của AdMob không được dùng tới. Sẽ xoá:\n• {list}\n\n" +
                    "Giữ nguyên plugin Google Mobile Ads (cần cho CMP/GDPR và adapter Google của MAX).\n" +
                    "Quay lại dùng AdMob thì cài lại adapter ở GameUp → SDK → Setup Dependencies.\n\nNên commit trước khi gỡ.",
                    "Gỡ adapter",
                    "Hủy"))
                return;

            ClearPendingBatch();
            var paths = adapters.Select(p => p.InstalledAssetPath).ToList();
            bool removedAll = TryDeleteAssets(paths, out string error, out var failedPaths);

            AssetDatabase.Refresh();
            foreach (var window in Resources.FindObjectsOfTypeAll<GameUpDependenciesWindow>())
                window.RefreshStatus(syncDefines: false);

            if (removedAll)
            {
                Debug.Log($"[GameUpSDK] Đã gỡ adapter AdMob (chỉ dùng MAX): {string.Join(", ", adapters.Select(p => p.DisplayName))}.");
            }
            else
            {
                EditorUtility.DisplayDialog("GameUp SDK — Gỡ adapter AdMob chưa xong",
                    $"{error}\nCòn lại:\n• {string.Join("\n• ", failedPaths)}", "OK");
            }
            // Dependencies.xml của adapter đã mất: resolve lại để gradle bỏ thư viện native chỉ adapter AdMob cần.
            if (!EditorApplication.ExecuteMenuItem(AndroidResolveMenuPath))
                Debug.LogWarning($"[GameUpSDK] Chạy {AndroidResolveMenuPath} để gradle bỏ thư viện của adapter vừa gỡ.");
        }
    }
}
