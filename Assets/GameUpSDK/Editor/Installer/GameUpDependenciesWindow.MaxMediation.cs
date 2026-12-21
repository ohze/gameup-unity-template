using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEngine;
using UnityEngine.Networking;

namespace GameUp.SDK.Installer
{
    /// <summary>Tab "MAX Mediation": cài / cập nhật / gỡ bộ adapter mặc định của AppLovin MAX qua UPM.</summary>
    public partial class GameUpDependenciesWindow
    {
        private const string ManifestPath = "Packages/manifest.json";
        private const string TargetMaxPluginVersion = "8.7.1";
        private const string SessionKeyMaxAdapterPrefix = "GameUpSDK_MaxAdapter_";
        private const int MaxLookupTimeoutSeconds = 20;

        /// <summary>Trạng thái một adapter trên một nền tảng.</summary>
        private class MaxAdapterState
        {
            public MaxAdapterNetwork Network;
            public bool IsIOS;
            public string PackageId;

            /// <summary>Version UPM trong manifest, null nếu chưa cài qua UPM.</summary>
            public string InstalledUpm;

            /// <summary>Version trong Assets/MaxSdk/Mediation (cài bằng Integration Manager).</summary>
            public string InstalledInAssets;

            /// <summary>Native SDK đang bị AdMob ghim, null = không ràng buộc.</summary>
            public string NativePrefix;

            public string TargetUpm;

            /// <summary>Không có adapter MAX nào khớp native SDK của AdMob → lấy bản mới nhất, có nguy cơ xung đột.</summary>
            public bool HasConflict;

            public string Error;

            public bool IsInstalled => InstalledUpm != null || InstalledInAssets != null;
            public bool NeedsInstall => !IsInstalled && TargetUpm != null;
            public bool NeedsUpdate => InstalledUpm != null && TargetUpm != null && InstalledUpm != TargetUpm;
        }

        private readonly List<MaxAdapterState> _maxAdapters = new List<MaxAdapterState>();
        private readonly Dictionary<MaxAdapterState, UnityWebRequest> _maxAdapterRequests =
            new Dictionary<MaxAdapterState, UnityWebRequest>();

        private string _maxPluginVersion;
        private bool _maxLookupStarted;

        // ─── Trạng thái ──────────────────────────────────────────────────────────

        private void RefreshMaxAdapters()
        {
            _maxPluginVersion = MaxAdapterCatalog.ReadPluginVersion();
            var manifest = File.Exists(ManifestPath)
                ? MaxAdapterCatalog.ReadManifestAdapters(File.ReadAllText(ManifestPath))
                : new Dictionary<string, string>();

            CancelMaxAdapterLookup();
            _maxAdapters.Clear();
            foreach (var network in MaxAdapterCatalog.DefaultNetworks)
            {
                _maxAdapters.Add(CreateMaxAdapterState(network, false, manifest));
                _maxAdapters.Add(CreateMaxAdapterState(network, true, manifest));
            }
        }

        private static MaxAdapterState CreateMaxAdapterState(MaxAdapterNetwork network, bool isIOS, Dictionary<string, string> manifest)
        {
            string packageId = network.GetPackageId(isIOS);
            manifest.TryGetValue(packageId, out string installed);
            return new MaxAdapterState
            {
                Network = network,
                IsIOS = isIOS,
                PackageId = packageId,
                InstalledUpm = installed,
                InstalledInAssets = MaxAdapterCatalog.ReadAssetsVersion(network, isIOS),
                NativePrefix = MaxAdapterCatalog.ReadAdMobNativePrefix(network, isIOS)
            };
        }

        /// <summary>Tra bản phù hợp trên registry của AppLovin; kết quả giữ trong SessionState để không tải lại sau mỗi lần compile.</summary>
        private void StartMaxAdapterLookup(bool forceNetwork)
        {
            CancelMaxAdapterLookup();
            _maxLookupStarted = true;

            foreach (var state in _maxAdapters)
            {
                state.Error = null;
                if (!forceNetwork && TryApplyCachedMaxTarget(state)) continue;

                var request = UnityWebRequest.Get(MaxAdapterCatalog.RegistryUrl + state.PackageId);
                request.timeout = MaxLookupTimeoutSeconds;
                _maxAdapterRequests[state] = request;
                request.SendWebRequest().completed += _ => OnMaxAdapterLookupCompleted(state, request);
            }
            Repaint();
        }

        private void OnMaxAdapterLookupCompleted(MaxAdapterState state, UnityWebRequest request)
        {
            // Đã hủy (đóng cửa sổ / tra lại) → request đã được dispose ở CancelMaxAdapterLookup.
            if (this == null || !_maxAdapterRequests.TryGetValue(state, out var current) || current != request) return;

            _maxAdapterRequests.Remove(state);
            try
            {
                if (request.result == UnityWebRequest.Result.Success) ResolveMaxTarget(state, request.downloadHandler.text);
                else state.Error = $"Không tra được version: {request.error}";
            }
            catch (Exception exception)
            {
                state.Error = $"Metadata lỗi: {exception.Message}";
            }
            finally
            {
                request.Dispose();
            }
            Repaint();
        }

        private void ResolveMaxTarget(MaxAdapterState state, string registryJson)
        {
            bool allowSwiftPackageOnly = !state.IsIOS || !MaxAdapterCatalog.SupportsCocoaPods(_maxPluginVersion);
            state.TargetUpm = MaxAdapterCatalog.PickVersion(registryJson, state.NativePrefix, allowSwiftPackageOnly);
            state.HasConflict = false;

            if (state.TargetUpm == null && state.NativePrefix != null)
            {
                state.TargetUpm = MaxAdapterCatalog.PickVersion(registryJson, null, allowSwiftPackageOnly);
                state.HasConflict = state.TargetUpm != null;
            }

            if (state.TargetUpm == null)
            {
                state.Error = "Registry không có bản nào phù hợp.";
                return;
            }
            SessionState.SetString(GetMaxCacheKey(state), $"{state.TargetUpm}|{state.HasConflict}");
        }

        private bool TryApplyCachedMaxTarget(MaxAdapterState state)
        {
            string[] parts = SessionState.GetString(GetMaxCacheKey(state), string.Empty).Split('|');
            if (parts.Length != 2) return false;
            state.TargetUpm = parts[0];
            state.HasConflict = parts[1] == bool.TrueString;
            return true;
        }

        /// <summary>Khóa gồm cả ràng buộc: đổi version GMA / plugin MAX thì phải chọn lại.</summary>
        private string GetMaxCacheKey(MaxAdapterState state) =>
            $"{SessionKeyMaxAdapterPrefix}{state.PackageId}_{state.NativePrefix}_{MaxAdapterCatalog.SupportsCocoaPods(_maxPluginVersion)}";

        private void CancelMaxAdapterLookup()
        {
            var requests = _maxAdapterRequests.Values.ToList();
            _maxAdapterRequests.Clear();
            foreach (var request in requests) request.Dispose();
            _maxLookupStarted = false;
        }

        // ─── GUI ─────────────────────────────────────────────────────────────────

        private void DrawMaxMediationTab()
        {
            if (!_maxLookupStarted) StartMaxAdapterLookup(forceNetwork: false);

            int installed = MaxAdapterCatalog.DefaultNetworks.Count(IsMaxNetworkInstalled);
            bool isLookingUp = _maxAdapterRequests.Count > 0;

            EditorGUILayout.BeginHorizontal(_rowStyle);
            EditorGUILayout.BeginVertical();
            GUILayout.Label($"MAX Mediation Adapters — {installed}/{MaxAdapterCatalog.DefaultNetworks.Count} đã cài", _cardTitleStyle);
            GUILayout.Label("Bộ mặc định của GameUp, cài qua UPM registry chính thức của AppLovin. Mạng AppLovin có sẵn trong plugin.", _mutedStyle);
            EditorGUILayout.EndVertical();
            GUILayout.FlexibleSpace();
            EditorGUI.BeginDisabledGroup(isLookingUp);
            if (GUILayout.Button(isLookingUp ? "Đang tra version…" : "Kiểm tra bản mới nhất", EditorStyles.miniButton,
                    GUILayout.Width(170), GUILayout.Height(20)))
                RunAfterGui(RecheckMaxAdapters);
            EditorGUI.EndDisabledGroup();
            EditorGUILayout.EndHorizontal();
            DrawSeparatorLine(SeparatorColor, 1f);

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            DrawMaxPluginStatus();
            DrawMaxBulkActions(isLookingUp);
            foreach (var network in MaxAdapterCatalog.DefaultNetworks) DrawMaxNetworkRow(network, isLookingUp);

            EditorGUILayout.Space(6);
            EditorGUILayout.HelpBox(
                "Sau khi cài: Assets → External Dependency Manager → Android Resolver → Force Resolve. " +
                "Bật từng mạng trên dashboard MAX (Mediation → Manage → Networks) và kiểm tra bằng Mediation Debugger trên máy thật.",
                MessageType.Info);
            EditorGUILayout.Space(8);
            EditorGUILayout.EndScrollView();
        }

        private void DrawMaxPluginStatus()
        {
            var plugin = FindPackageByAssembly(MaxAssemblyName);
            if (_maxPluginVersion == null)
            {
                EditorGUILayout.HelpBox(
                    plugin.IsInstalled
                        ? "Plugin MAX đang cài qua Package Manager — cập nhật bằng AppLovin Integration Manager."
                        : "Chưa cài plugin AppLovin MAX.",
                    plugin.IsInstalled ? MessageType.Info : MessageType.Warning);
                if (plugin.IsInstalled) return;

                EditorGUI.BeginDisabledGroup(IsInstallOrDownloadBusy());
                if (GUILayout.Button("⬇  Cài plugin MAX + toàn bộ adapter mặc định", GUILayout.Height(30)))
                    RunAfterGui(StartMaxInstall);
                EditorGUI.EndDisabledGroup();
                return;
            }

            bool isOutdated = Version.TryParse(_maxPluginVersion, out var current) && current < new Version(TargetMaxPluginVersion);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.HelpBox(
                isOutdated
                    ? $"Plugin AppLovin MAX {_maxPluginVersion} — có bản {TargetMaxPluginVersion}. Đây là bản cuối còn CocoaPods; 9.x chỉ hỗ trợ " +
                      "Swift Package trên iOS nên chưa dùng chung được với Google Mobile Ads / LevelPlay."
                    : $"Plugin AppLovin MAX {_maxPluginVersion}.",
                isOutdated ? MessageType.Warning : MessageType.None);
            if (isOutdated)
            {
                EditorGUI.BeginDisabledGroup(IsInstallOrDownloadBusy());
                if (GUILayout.Button($"Cập nhật plugin {TargetMaxPluginVersion}", GUILayout.Width(170), GUILayout.Height(38)))
                    RunAfterGui(() => StartMaxPluginUpdate(plugin));
                EditorGUI.EndDisabledGroup();
            }
            EditorGUILayout.EndHorizontal();
        }

        private void DrawMaxBulkActions(bool isLookingUp)
        {
            var missing = _maxAdapters.Where(s => s.NeedsInstall).ToList();
            var outdated = _maxAdapters.Where(s => s.NeedsUpdate).ToList();

            EditorGUILayout.BeginHorizontal();
            EditorGUI.BeginDisabledGroup(isLookingUp || missing.Count == 0);
            if (GUILayout.Button(missing.Count > 0 ? $"⬇  Cài tất cả adapter còn thiếu ({CountNetworks(missing)} mạng)" : "✓  Đã đủ adapter mặc định",
                    GUILayout.Height(30)))
                RunAfterGui(() => ConfirmAndApplyMaxAdapters(missing));
            EditorGUI.EndDisabledGroup();

            EditorGUI.BeginDisabledGroup(isLookingUp || outdated.Count == 0);
            if (GUILayout.Button($"Đồng bộ version ({CountNetworks(outdated)} mạng)", GUILayout.Width(190), GUILayout.Height(30)))
                RunAfterGui(() => ConfirmAndApplyMaxAdapters(outdated));
            EditorGUI.EndDisabledGroup();
            EditorGUILayout.EndHorizontal();
        }

        private static int CountNetworks(List<MaxAdapterState> states) => states.Select(s => s.Network).Distinct().Count();

        private void DrawMaxNetworkRow(MaxAdapterNetwork network, bool isLookingUp)
        {
            var states = _maxAdapters.Where(s => s.Network == network).ToList();
            bool isInstalled = states.All(s => s.IsInstalled);
            var statusColor = isInstalled ? InstalledColor : MissingColor;

            var rect = EditorGUILayout.BeginHorizontal(_rowStyle);
            if (Event.current.type == EventType.Repaint)
            {
                EditorGUI.DrawRect(rect, Tint(statusColor, isInstalled ? 0.07f : 0.12f));
                EditorGUI.DrawRect(new Rect(rect.x, rect.y, 3f, rect.height), statusColor);
            }

            EditorGUILayout.BeginVertical();
            GUILayout.Label(network.DisplayName, EditorStyles.boldLabel);
            _badgeStyle.normal.textColor = statusColor;
            GUILayout.Label(isInstalled ? "ĐÃ CÀI" : states.Any(s => s.IsInstalled) ? "THIẾU MỘT NỀN TẢNG" : "CHƯA CÀI", _badgeStyle);
            foreach (var state in states) DrawMaxAdapterVersion(state);
            EditorGUILayout.EndVertical();

            EditorGUILayout.BeginVertical(GUILayout.Width(150));
            EditorGUI.BeginDisabledGroup(isLookingUp);
            var changes = states.Where(s => s.NeedsInstall || s.NeedsUpdate).ToList();
            if (changes.Count > 0 && GUILayout.Button(changes.Any(s => s.NeedsInstall) ? "⬇  Cài adapter" : "Đồng bộ version",
                    GUILayout.Width(150), GUILayout.Height(24)))
                RunAfterGui(() => ConfirmAndApplyMaxAdapters(changes));

            var removable = states.Where(s => s.InstalledUpm != null).ToList();
            if (removable.Count > 0 && GUILayout.Button("Gỡ adapter", GUILayout.Width(150), GUILayout.Height(22)))
                RunAfterGui(() => ConfirmAndRemoveMaxAdapters(network, removable));
            EditorGUI.EndDisabledGroup();
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();
            DrawSeparatorLine(SeparatorColor, 1f);
        }

        private void DrawMaxAdapterVersion(MaxAdapterState state)
        {
            string platform = state.IsIOS ? "iOS" : "Android";
            string installed = state.InstalledUpm != null
                ? MaxAdapterCatalog.DecodeVersion(state.InstalledUpm)
                : state.InstalledInAssets != null
                    ? $"{state.InstalledInAssets} (trong Assets, quản lý bằng Integration Manager)"
                    : "chưa cài";
            string target = _maxAdapterRequests.ContainsKey(state) ? "đang tra…" : MaxAdapterCatalog.DecodeVersion(state.TargetUpm) ?? "—";
            string reason = state.NativePrefix != null && !state.HasConflict ? $" (khớp native {state.NativePrefix} của AdMob)" : string.Empty;
            GUILayout.Label($"{platform}: {installed}  ·  bản phù hợp: {target}{reason}", _mutedStyle);

            if (!string.IsNullOrEmpty(state.Error)) GUILayout.Label(state.Error, _mutedStyle);
            if (state.HasConflict)
            {
                EditorGUILayout.HelpBox(
                    $"{platform}: AdMob đang ghim native SDK {state.NativePrefix} nhưng MAX không có adapter tương ứng — có thể lỗi resolve. " +
                    "Cập nhật adapter bên AdMob Mediation cho khớp.",
                    MessageType.Warning);
            }
        }

        /// <summary>Nhắc ở tab Dependencies khi đã cài MAX mà thiếu adapter mặc định (thiếu adapter = mạng đó không bao giờ có ad).</summary>
        private void DrawMissingMaxAdaptersNotice()
        {
            if (FindPackageByAssembly(MaxAssemblyName)?.IsInstalled != true) return;

            var missing = MaxAdapterCatalog.DefaultNetworks.Where(n => !IsMaxNetworkInstalled(n)).Select(n => n.DisplayName).ToList();
            if (missing.Count == 0) return;

            EditorGUILayout.HelpBox($"AppLovin MAX còn thiếu adapter mặc định: {string.Join(", ", missing)}.", MessageType.Warning);
            if (GUILayout.Button("Mở tab MAX Mediation")) _activeTab = WindowTab.MaxMediation;
        }

        private bool IsMaxNetworkInstalled(MaxAdapterNetwork network) =>
            _maxAdapters.Where(s => s.Network == network).All(s => s.IsInstalled);

        // ─── Hành động ───────────────────────────────────────────────────────────

        /// <summary>Hộp thoại và việc đổi danh sách giữa chừng OnGUI làm lệch layout group → chạy sau khi vẽ xong.</summary>
        private void RunAfterGui(Action action)
        {
            EditorApplication.delayCall += () =>
            {
                if (this != null) action();
            };
        }

        private void RecheckMaxAdapters()
        {
            RefreshMaxAdapters();
            StartMaxAdapterLookup(forceNetwork: true);
        }

        private void ConfirmAndApplyMaxAdapters(List<MaxAdapterState> states)
        {
            string list = string.Join("\n", states.Select(s =>
                $"• {s.Network.DisplayName} {(s.IsIOS ? "iOS" : "Android")} {MaxAdapterCatalog.DecodeVersion(s.TargetUpm)}"));
            if (!EditorUtility.DisplayDialog("Cài adapter MAX",
                    $"Ghi vào Packages/manifest.json (kèm scoped registry của AppLovin):\n\n{list}", "Cài", "Hủy"))
                return;

            WriteMaxManifest(states.ToDictionary(s => s.PackageId, s => s.TargetUpm), Array.Empty<string>());
        }

        private void ConfirmAndRemoveMaxAdapters(MaxAdapterNetwork network, List<MaxAdapterState> states)
        {
            if (!EditorUtility.DisplayDialog("Gỡ adapter MAX", $"Gỡ {network.DisplayName} khỏi Packages/manifest.json?", "Gỡ", "Hủy")) return;
            WriteMaxManifest(new Dictionary<string, string>(), states.Select(s => s.PackageId));
        }

        private void WriteMaxManifest(Dictionary<string, string> install, IEnumerable<string> remove)
        {
            try
            {
                File.WriteAllText(ManifestPath, MaxAdapterCatalog.ApplyToManifest(File.ReadAllText(ManifestPath), install, remove));
            }
            catch (Exception exception)
            {
                Debug.LogError($"[GameUpSDK] Không sửa được {ManifestPath}: {exception.Message}");
                return;
            }

            RefreshMaxAdapters();
            Client.Resolve();
        }

        /// <summary>
        /// Import đè plugin mới, giống cách Integration Manager của AppLovin cập nhật. Các file bị bỏ ở bản mới
        /// (MaxUserService*) ở bản 8.6.4 đã là file rỗng nên còn lại cũng vô hại.
        /// </summary>
        private void StartMaxPluginUpdate(PackageDef plugin)
        {
            if (!EditorUtility.DisplayDialog("Cập nhật AppLovin MAX",
                    $"Tải và import plugin {TargetMaxPluginVersion} đè lên bản {_maxPluginVersion} trong Assets/MaxSdk. Nên commit trước.", "Cập nhật", "Hủy"))
                return;

            plugin.InstallError = null;
            StartParallelDownloadAndImport(new List<PackageDef> { plugin }, onAllDone: () => RefreshStatus());
        }
    }
}
