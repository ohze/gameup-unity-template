using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

namespace GameUp.SDK.Installer
{
    /// <summary>
    /// Cập nhật cả bộ SDK quảng cáo trong một lượt: Google Mobile Ads, plugin MAX, adapter AdMob đã cài, adapter MAX mặc định.
    /// Các bản này ràng buộc nhau về native SDK nên cập nhật lẻ từng cái dễ lệch version.
    /// </summary>
    public partial class GameUpDependenciesWindow
    {
        private const string SessionKeyApplyMaxAdapters = "GameUpSDK_ApplyMaxAdaptersAfterUpdate";
        private const int GmaLookupTimeoutSeconds = 20;

        /// <summary>File của GMA cũ mà bản mới thay bằng tên khác; còn sót lại thì iOS trùng symbol.</summary>
        private static readonly string[] s_obsoleteGmaPaths = { "Assets/Plugins/iOS/unity-plugin-library.a" };

        /// <summary>GMA sẽ cài trong lượt cập nhật đang chạy: adapter phải chọn theo bản này chứ không theo bản cũ.</summary>
        private static string s_plannedGmaVersion;

        private UnityWebRequest _gmaLookupRequest;
        private string _latestGmaVersion;

        /// <summary>Một file tải lỗi thì không import gì: GMA cũ đi với adapter mới là lỗi compile.</summary>
        private bool _requireAllDownloads;

        [MenuItem("GameUp/SDK/Update Ad SDKs (AdMob + MAX + adapters)")]
        private static void MenuUpdateAdSdks()
        {
            ShowWindow();
            GetWindow<GameUpDependenciesWindow>().StartAdSdkUpdate(includeMax: true);
        }

        [MenuItem("GameUp/SDK/Cài AppLovin MAX + adapter mặc định")]
        private static void MenuInstallMax()
        {
            ShowWindow();
            GetWindow<GameUpDependenciesWindow>().StartMaxInstall();
        }

        /// <summary>Cài plugin MAX (nếu thiếu) rồi toàn bộ adapter mặc định, không cần bấm thêm bước nào.</summary>
        private void StartMaxInstall()
        {
            if (IsInstallOrDownloadBusy()) return;

            RefreshStatus();
            var plugin = FindPackageByAssembly(MaxAssemblyName);
            var packages = new List<PackageDef>();
            if (!plugin.IsInstalled) packages.Add(plugin);
            ImportThenApplyMaxAdapters(packages, applyMaxAdapters: true);
        }

        private void DrawAdSdkUpdateCard()
        {
            bool isGmaInstalled = _installedGmaVersion != null;
            if (!isGmaInstalled && _maxPluginVersion == null) return;

            EditorGUILayout.Space(4);
            string versions = string.Join("  ·  ", new[]
            {
                isGmaInstalled ? $"Google Mobile Ads {_installedGmaVersion}" : null,
                _maxPluginVersion != null ? $"AppLovin MAX {_maxPluginVersion}" : null
            }.Where(text => text != null));
            string skipped = _latestGmaVersion != null && Version.TryParse(_latestGmaVersion, out var latest)
                                                        && latest >= GmaReleaseCatalog.FirstUnsupportedVersion
                ? $"\nGoogle Mobile Ads đã có {_latestGmaVersion} nhưng từ {GmaReleaseCatalog.FirstUnsupportedVersion} plugin tự thêm EDM thứ hai và adapter bỏ CocoaPods, nên công cụ dừng ở bản thấp hơn."
                : string.Empty;
            EditorGUILayout.HelpBox(
                $"Đang cài: {versions}.\nNút dưới đưa plugin và adapter lên bản mới nhất dùng chung được với nhau. Nên commit trước.{skipped}",
                MessageType.None);

            EditorGUI.BeginDisabledGroup(IsInstallOrDownloadBusy());
            if (GUILayout.Button("⟳  Cập nhật toàn bộ SDK quảng cáo", GUILayout.Height(28)))
                RunAfterGui(() => StartAdSdkUpdate(includeMax: true));
            EditorGUI.EndDisabledGroup();
        }

        private void StartAdSdkUpdate(bool includeMax)
        {
            if (IsInstallOrDownloadBusy()) return;

            RefreshStatus();
            if (_installedGmaVersion == null)
            {
                ImportAdSdkUpdate(includeMax);
                return;
            }

            var request = UnityWebRequest.Get(GmaReleaseCatalog.RegistryUrl);
            request.timeout = GmaLookupTimeoutSeconds;
            _gmaLookupRequest = request;
            request.SendWebRequest().completed += _ => OnGmaLookupCompleted(request, includeMax);
            Repaint();
        }

        private void OnGmaLookupCompleted(UnityWebRequest request, bool includeMax)
        {
            // Cửa sổ đã đóng → CancelGmaLookup đã dispose request.
            if (this == null || _gmaLookupRequest != request) return;

            _gmaLookupRequest = null;
            string error = request.result == UnityWebRequest.Result.Success ? null : request.error;
            string json = error == null ? request.downloadHandler.text : null;
            request.Dispose();

            string target = null;
            if (error == null && !GmaReleaseCatalog.TryPickVersion(json, out target, out _latestGmaVersion))
                error = "metadata không có bản phù hợp";
            if (error != null)
            {
                var admob = s_packages.First(IsAdMobPackage);
                admob.InstallError = $"Không tra được bản Google Mobile Ads mới nhất: {error}";
                Debug.LogError($"[GameUpSDK] {admob.InstallError}");
                Repaint();
                return;
            }

            // Không hạ version nếu project đã tự lên bản cao hơn.
            s_plannedGmaVersion = IsOlder(_installedGmaVersion, target) ? target : _installedGmaVersion;
            _afterAdapterVersionsResolved = () => ImportAdSdkUpdate(includeMax);
            StartAdapterVersionLookup(forceNetwork: true);
        }

        private void ImportAdSdkUpdate(bool includeMax)
        {
            var packages = new List<PackageDef>();
            if (IsOlder(_installedGmaVersion, s_plannedGmaVersion))
            {
                var admob = s_packages.First(IsAdMobPackage);
                admob.BundledFileNames = new[] { GmaReleaseCatalog.GetFileName(s_plannedGmaVersion) };
                admob.HostedUrls = new[] { GmaReleaseCatalog.GetDownloadUrl(s_plannedGmaVersion) };
                packages.Add(admob);
            }

            if (includeMax && IsOlder(_maxPluginVersion, TargetMaxPluginVersion))
                packages.Add(FindPackageByAssembly(MaxAssemblyName));

            var adapters = GetAdMobMediationAdapters().Where(NeedsAdapterUpdate).ToList();
            foreach (var adapter in adapters) _adapterCleanReinstall.Add(adapter);
            packages.AddRange(adapters);

            ImportThenApplyMaxAdapters(packages, includeMax && _maxPluginVersion != null);
        }

        private void ImportThenApplyMaxAdapters(List<PackageDef> packages, bool applyMaxAdapters)
        {
            SessionState.SetBool(SessionKeyApplyMaxAdapters, applyMaxAdapters);
            if (packages.Count == 0)
            {
                s_plannedGmaVersion = null;
                Debug.Log("[GameUpSDK] Plugin và adapter AdMob đã ở bản mới nhất dùng được.");
                RefreshStatus();
                return;
            }

            Debug.Log($"[GameUpSDK] Cập nhật SDK quảng cáo: {string.Join(", ", packages.Select(p => p.BundledFileNames[0]))}");
            _requireAllDownloads = true;
            StartParallelDownloadAndImport(packages, onAllDone: () =>
            {
                _requireAllDownloads = false;
                s_plannedGmaVersion = null;
                _adapterCleanReinstall.Clear();
                RefreshStatus();
            });
        }

        /// <summary>
        /// Adapter MAX chọn theo native SDK của AdMob nên chỉ tra được sau khi import xong; cờ nằm trong SessionState
        /// để sống qua domain reload.
        /// </summary>
        private void ContinueMaxAdapterUpdate()
        {
            if (!SessionState.GetBool(SessionKeyApplyMaxAdapters, false)) return;
            if (_pendingImports.Count > 0 || EditorApplication.isCompiling || IsInstallOrDownloadBusy()) return;

            if (!_maxLookupStarted) StartMaxAdapterLookup(forceNetwork: false);
            if (_maxAdapterRequests.Count > 0) return;

            SessionState.EraseBool(SessionKeyApplyMaxAdapters);
            foreach (var failed in _maxAdapters.Where(s => s.Error != null))
                Debug.LogWarning($"[GameUpSDK] Adapter MAX {failed.PackageId}: {failed.Error}");

            var changes = _maxAdapters.Where(s => s.NeedsInstall || s.NeedsUpdate).ToList();
            if (changes.Count == 0) return;

            Debug.Log($"[GameUpSDK] Cập nhật adapter MAX: {string.Join(", ", changes.Select(s => $"{s.PackageId} {MaxAdapterCatalog.DecodeVersion(s.TargetUpm)}"))}");
            WriteMaxManifest(changes.ToDictionary(s => s.PackageId, s => s.TargetUpm), Array.Empty<string>());
        }

        /// <summary>Huỷ cả lượt khi có file tải lỗi; trả về true nếu đã huỷ.</summary>
        private bool TryAbortIncompleteUpdate()
        {
            if (!_requireAllDownloads || !_parallelTasks.Any(t => t.HasError)) return false;

            string failed = string.Join(", ", _parallelTasks.Where(t => t.HasError).Select(t => $"{t.FileName}: {t.ErrorMessage}"));
            foreach (var pkg in _parallelTasks.Select(t => t.Pkg).Distinct())
            {
                pkg.IsInstalling = false;
                pkg.InstallError = $"Đã huỷ cập nhật, project giữ nguyên. File tải lỗi: {failed}";
            }
            SessionState.EraseBool(SessionKeyApplyMaxAdapters);
            Debug.LogError($"[GameUpSDK] Huỷ cập nhật SDK quảng cáo, chưa đổi gì trong project. File tải lỗi: {failed}");
            return true;
        }

        private static void RemoveObsoleteGmaFiles(PackageDef pkg)
        {
            if (!IsAdMobPackage(pkg)) return;
            foreach (string path in s_obsoleteGmaPaths)
            {
                if (!string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(path, AssetPathToGUIDOptions.OnlyExistingAssets)))
                    AssetDatabase.DeleteAsset(path);
            }
        }

        private void CancelGmaLookup()
        {
            _gmaLookupRequest?.Dispose();
            _gmaLookupRequest = null;
        }

        private static bool IsOlder(string installed, string target) =>
            Version.TryParse(installed ?? string.Empty, out var current)
            && Version.TryParse(target ?? string.Empty, out var wanted)
            && current < wanted;
    }
}
