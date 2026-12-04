using System;
using System.Collections.Generic;
using GameUp.Core;
using UnityEngine;

namespace GameUp.SDK
{
    /// <summary>Bảng test quảng cáo: thu gọn/mở rộng được, hiện trạng thái từng mediation và mạng đã phục vụ impression.</summary>
    public class AdsExample : MonoBehaviour
    {
        private enum PanelMode { Collapsed, Half, Full }

        private enum Tone { Info, Success, Error, Impression }

        private struct LogEntry
        {
            public string Text;
            public Tone Tone;
        }

        private struct ImpressionEntry
        {
            public string Source;
            public string Detail;
        }

        private const float VirtualWidth = 400f;
        private const float HeaderHeight = 44f;
        private const float StatusInterval = 0.5f;
        private const float DragThreshold = 10f;
        private const int MaxLogs = 30;
        private const int MaxImpressions = 10;

        private static readonly AdUnitType[] Formats =
        {
            AdUnitType.Banner, AdUnitType.Interstitial, AdUnitType.RewardedVideo,
            AdUnitType.AppOpen, AdUnitType.NativeAd, AdUnitType.NativeOverlay
        };

        private readonly Dictionary<AdUnitType, string> _where = new Dictionary<AdUnitType, string>
        {
            { AdUnitType.Banner, "main" },
            { AdUnitType.Interstitial, "end_game_revive" },
            { AdUnitType.RewardedVideo, "claim_double_gold" },
            { AdUnitType.AppOpen, "resume_app" },
            { AdUnitType.NativeAd, "native_menu" },
            { AdUnitType.NativeOverlay, "default" }
        };

        private readonly Dictionary<AdUnitType, List<string>> _placements = new Dictionary<AdUnitType, List<string>>();
        private readonly Dictionary<AdUnitType, Dictionary<MediationProvider, bool>> _ready =
            new Dictionary<AdUnitType, Dictionary<MediationProvider, bool>>();
        private readonly Dictionary<AdUnitType, string> _lastSource = new Dictionary<AdUnitType, string>();
        private readonly HashSet<string> _expanded = new HashSet<string> { "networks", "impressions", "Banner" };
        private readonly HashSet<IAdFormat> _wiredFormats = new HashSet<IAdFormat>();
        private readonly List<Action> _unsubscribes = new List<Action>();
        private readonly List<LogEntry> _logs = new List<LogEntry>();
        private readonly List<ImpressionEntry> _impressions = new List<ImpressionEntry>();
        private readonly List<Texture2D> _textures = new List<Texture2D>();

        private PanelMode _mode = PanelMode.Half;
        private int _currentLevel = 1;
        private Vector2 _scroll;
        private Vector2 _dragDistance;
        private bool _isDragging;
        private float _nextStatusTime;
        private bool _isDestroyed;
        private RuntimeCollapsibleUI _nativeBannerUI;
        private bool _isNativeBannerUIVisible;

        private GUIStyle _panelStyle;
        private GUIStyle _headerStyle;
        private GUIStyle _titleStyle;
        private GUIStyle _labelStyle;
        private GUIStyle _bigStyle;
        private GUIStyle _buttonStyle;
        private GUIStyle _primaryStyle;
        private GUIStyle _sectionStyle;
        private GUIStyle _fieldStyle;

        private void Awake()
        {
            AdsEvent.CaptureAdSource = true;
            AdsEvent.OnImpressionDataReady += OnImpression;
        }

        private void Start()
        {
            AdsManager.Instance.AddCondition(new CappingTimeCondition(AdUnitType.Interstitial, 15f, 0f));
            foreach (var type in Formats) _placements[type] = CollectPlacements(type);
            AddLog("Sẵn sàng. Bấm vào tiêu đề từng mục để mở/thu gọn.", Tone.Info);
        }

        private void OnDestroy()
        {
            _isDestroyed = true;
            AdsEvent.CaptureAdSource = false;
            AdsEvent.OnImpressionDataReady -= OnImpression;
            foreach (var unsubscribe in _unsubscribes) unsubscribe();
            foreach (var texture in _textures) Destroy(texture);
            if (_nativeBannerUI != null) Destroy(_nativeBannerUI.gameObject);
        }

        private void Update()
        {
            if (Time.unscaledTime < _nextStatusTime) return;
            _nextStatusTime = Time.unscaledTime + StatusInterval;
            RefreshStatus();
        }

        // ---------------------------------------------------------------- Dữ liệu

        private void RefreshStatus()
        {
            foreach (var pair in AdsManager.Instance.Networks)
            {
                if (!pair.Value.IsInitialized) continue;
                foreach (var type in Formats)
                {
                    var format = GetFormat(pair.Value, type);
                    if (format == null) continue;
                    if (_wiredFormats.Add(format)) WireFormat(format, type, pair.Key);
                    if (_mode == PanelMode.Collapsed) continue;

                    if (!_ready.TryGetValue(type, out var byProvider))
                        _ready[type] = byProvider = new Dictionary<MediationProvider, bool>();
                    byProvider[pair.Key] = format.IsAvailable(_where[type]);
                }
            }
        }

        private void WireFormat(IAdFormat format, AdUnitType type, MediationProvider provider)
        {
            string tag = $"{type} · {ProviderName(provider)}";
            Action<string> loaded = where => PostLog($"{tag}: đã load [{where}]", Tone.Success);
            Action<string, string> loadFailed = (where, error) => PostLog($"{tag}: load lỗi [{where}] {error}", Tone.Error);
            Action<string> displayed = where => PostLog($"{tag}: ĐANG HIỂN THỊ [{where}]", Tone.Success);
            Action<string, string> displayFailed = (where, error) => PostLog($"{tag}: show lỗi [{where}] {error}", Tone.Error);
            Action<string> closed = where => PostLog($"{tag}: đã đóng [{where}]", Tone.Info);

            format.OnAdLoaded += loaded;
            format.OnAdLoadFailed += loadFailed;
            format.OnAdDisplayed += displayed;
            format.OnAdDisplayFailed += displayFailed;
            format.OnAdClosed += closed;

            _unsubscribes.Add(() =>
            {
                format.OnAdLoaded -= loaded;
                format.OnAdLoadFailed -= loadFailed;
                format.OnAdDisplayed -= displayed;
                format.OnAdDisplayFailed -= displayFailed;
                format.OnAdClosed -= closed;
            });
        }

        private static IAdFormat GetFormat(IAdNetwork network, AdUnitType type)
        {
            switch (type)
            {
                case AdUnitType.Banner: return network.BannerAd;
                case AdUnitType.Interstitial: return network.InterstitialAd;
                case AdUnitType.RewardedVideo: return network.RewardedAd;
                case AdUnitType.AppOpen: return network.AppOpenAd;
                case AdUnitType.NativeAd: return network.NativeFullScreenAd;
                case AdUnitType.NativeOverlay: return (network as INativeOverlayNetwork)?.NativeOverlayAd;
                default: return null;
            }
        }

        private List<string> CollectPlacements(AdUnitType type)
        {
            var result = new List<string> { _where[type] };
            var config = GameUpAdsConfig.Instance;
            if (config == null) return result;

            AddPlacements(result, config.admob.units.Get(type));
            AddPlacements(result, config.max.units.Get(type));
            AddPlacements(result, config.ironSource.units.Get(type));
            return result;
        }

        private static void AddPlacements(List<string> result, AdUnitConfig unit)
        {
            if (unit == null) return;
            foreach (var placement in unit.GetAllPlacements())
            {
                if (!result.Contains(placement)) result.Add(placement);
            }
        }

        private void OnImpression(AdImpressionData data)
        {
            string source = data.Mediation == MediationProvider.Admob
                ? data.DebugAdSource ?? "AdMob (không rõ nguồn)"
                : data.AdNetwork ?? "không rõ";
            string revenue = data.Revenue.HasValue ? $"{data.Revenue.Value:0.######} {data.ResolvedCurrency}" : "-";
            string detail =
                $"{DateTime.Now:HH:mm:ss} · {data.AdFormat} · qua {ProviderName(data.Mediation)} · {revenue}\n" +
                $"{data.InstanceName} · {data.AdUnit}";

            _impressions.Insert(0, new ImpressionEntry { Source = source, Detail = detail });
            if (_impressions.Count > MaxImpressions) _impressions.RemoveAt(MaxImpressions);
            if (TryParseFormat(data.AdFormat, out var type)) _lastSource[type] = source;
            AddLog($"IMPRESSION {data.AdFormat}: {source} (qua {ProviderName(data.Mediation)})", Tone.Impression);
        }

        /// <summary>AdFormat mỗi mediation ghi một kiểu ("Rewarded_High", "rewarded_video", "INTER"…).</summary>
        private static bool TryParseFormat(string adFormat, out AdUnitType type)
        {
            string value = (adFormat ?? string.Empty).ToLowerInvariant();
            type = AdUnitType.Banner;
            if (value.StartsWith("native_overlay")) type = AdUnitType.NativeOverlay;
            else if (value.StartsWith("native")) type = AdUnitType.NativeAd;
            else if (value.StartsWith("inter")) type = AdUnitType.Interstitial;
            else if (value.StartsWith("reward")) type = AdUnitType.RewardedVideo;
            else if (value.StartsWith("appopen")) type = AdUnitType.AppOpen;
            else if (!value.StartsWith("banner")) return false;
            return true;
        }

        private static string ProviderName(MediationProvider provider)
        {
            switch (provider)
            {
                case MediationProvider.Admob: return "AdMob";
                case MediationProvider.Max: return "MAX";
                case MediationProvider.IronSource: return "LevelPlay";
                default: return "?";
            }
        }

        /// <summary>Callback SDK có thể về ngoài main thread.</summary>
        private void PostLog(string text, Tone tone) => MainThreadDispatcher.Enqueue(() => AddLog(text, tone));

        private void AddLog(string text, Tone tone)
        {
            if (_isDestroyed) return;
            _logs.Insert(0, new LogEntry { Text = $"{DateTime.Now:HH:mm:ss}  {text}", Tone = tone });
            if (_logs.Count > MaxLogs) _logs.RemoveAt(MaxLogs);
            GULogger.Log($"[AdsExample] {text}");
        }

        // ---------------------------------------------------------------- Khung UI

        private void OnGUI()
        {
            EnsureStyles();
            Rect safe = Screen.safeArea;
            float scale = Mathf.Max(0.1f, Mathf.Min(safe.width, safe.height) / VirtualWidth);
            var oldMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3(safe.x, Screen.height - safe.yMax, 0f), Quaternion.identity,
                new Vector3(scale, scale, 1f));

            float fullHeight = safe.height / scale;
            float height = _mode == PanelMode.Collapsed ? HeaderHeight
                : _mode == PanelMode.Half ? fullHeight * 0.55f : fullHeight;
            var panel = new Rect(0f, 0f, VirtualWidth, height);

            GUILayout.BeginArea(panel, _panelStyle);
            DrawHeader();
            if (_mode != PanelMode.Collapsed)
            {
                HandleDragScroll(new Rect(0f, HeaderHeight, panel.width, panel.height - HeaderHeight));
                _scroll = GUILayout.BeginScrollView(_scroll, GUIStyle.none, GUIStyle.none);
                DrawContent();
                GUILayout.EndScrollView();
            }

            GUILayout.EndArea();
            GUI.matrix = oldMatrix;
        }

        private void DrawHeader()
        {
            GUILayout.BeginHorizontal(_headerStyle, GUILayout.Height(HeaderHeight));
            string title = _impressions.Count > 0 ? $"ADS: {_impressions[0].Source}" : "ADS TEST";
            GUILayout.Label(title, _titleStyle, GUILayout.Width(206f), GUILayout.Height(36f));
            DrawModeButton("Thu", PanelMode.Collapsed);
            DrawModeButton("Nửa", PanelMode.Half);
            DrawModeButton("Full", PanelMode.Full);
            GUILayout.EndHorizontal();
        }

        private void DrawModeButton(string text, PanelMode mode)
        {
            if (GUILayout.Button(text, _mode == mode ? _primaryStyle : _buttonStyle, GUILayout.Width(56f),
                    GUILayout.Height(34f)))
            {
                _mode = mode;
            }
        }

        /// <summary>IMGUI không cuộn bằng ngón tay; kéo quá ngưỡng thì cuộn và huỷ cú bấm nút đang giữ.</summary>
        private void HandleDragScroll(Rect area)
        {
            var current = Event.current;
            if (current.type == EventType.MouseDown)
            {
                _isDragging = area.Contains(current.mousePosition);
                _dragDistance = Vector2.zero;
            }
            else if (current.rawType == EventType.MouseUp)
            {
                _isDragging = false;
            }
            else if (current.type == EventType.MouseDrag && _isDragging)
            {
                _dragDistance += current.delta;
                if (Mathf.Abs(_dragDistance.y) < DragThreshold) return;
                GUIUtility.hotControl = 0;
                _scroll.y = Mathf.Max(0f, _scroll.y - current.delta.y);
                current.Use();
            }
        }

        private void DrawContent()
        {
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Mở hết", _buttonStyle, GUILayout.Height(30f))) ExpandAll();
            if (GUILayout.Button("Thu gọn hết", _buttonStyle, GUILayout.Height(30f))) _expanded.Clear();
            GUILayout.EndHorizontal();

            if (DrawSection("networks", "Mediation", NetworksSummary())) DrawNetworks();
            if (DrawSection("impressions", "Mạng đã phục vụ", $"{_impressions.Count} impression")) DrawImpressions();
            foreach (var type in Formats)
            {
                if (DrawSection(type.ToString(), FormatTitle(type), ReadySummary(type))) DrawFormat(type);
            }

            if (DrawSection("logs", "Nhật ký", $"{_logs.Count} dòng")) DrawLogs();
            GUILayout.Space(12f);
        }

        private void ExpandAll()
        {
            _expanded.Add("networks");
            _expanded.Add("impressions");
            _expanded.Add("logs");
            foreach (var type in Formats) _expanded.Add(type.ToString());
        }

        private bool DrawSection(string key, string title, string summary)
        {
            GUILayout.Space(4f);
            bool open = _expanded.Contains(key);
            if (GUILayout.Button($"<b>{(open ? "[-]" : "[+]")} {title}</b>   {summary}", _sectionStyle,
                    GUILayout.Height(36f)))
            {
                if (open) _expanded.Remove(key);
                else _expanded.Add(key);
            }

            return open;
        }

        // ---------------------------------------------------------------- Các mục

        private static string NetworksSummary()
        {
            int total = 0;
            int initialized = 0;
            foreach (var network in AdsManager.Instance.Networks.Values)
            {
                total++;
                if (network.IsInitialized) initialized++;
            }

            return Colorize($"{initialized}/{total} đã init", initialized > 0 ? Tone.Success : Tone.Error);
        }

        private void DrawNetworks()
        {
            GUILayout.Label("Bấm để ưu tiên một mediation (mạng khác vẫn dự phòng):", _labelStyle);
            GUILayout.BeginHorizontal();
            var priority = AdsManager.Instance.mediationPriority;
            MediationProvider? selected = null;
            for (int i = 0; i < priority.Count; i++)
            {
                bool initialized = AdsManager.Instance.Networks.TryGetValue(priority[i], out var network) &&
                                   network.IsInitialized;
                string text = $"{i + 1}. {ProviderName(priority[i])}\n{(initialized ? "Đã init" : "Chưa init")}";
                if (GUILayout.Button(text, i == 0 ? _primaryStyle : _buttonStyle, GUILayout.Height(44f)))
                    selected = priority[i];
            }

            GUILayout.EndHorizontal();

            if (selected.HasValue)
            {
                priority.Remove(selected.Value);
                priority.Insert(0, selected.Value);
                AddLog($"Ưu tiên mediation: {ProviderName(selected.Value)}", Tone.Info);
            }

            DrawDebuggers();

            GUILayout.BeginHorizontal();
            GUILayout.Label($"Level giả lập: {_currentLevel}", _labelStyle, GUILayout.Height(32f));
            if (GUILayout.Button("-1", _buttonStyle, GUILayout.Width(56f), GUILayout.Height(32f)))
                _currentLevel = Mathf.Max(1, _currentLevel - 1);
            if (GUILayout.Button("+1", _buttonStyle, GUILayout.Width(56f), GUILayout.Height(32f))) _currentLevel++;
            GUILayout.EndHorizontal();
        }

        private void DrawDebuggers()
        {
            GUILayout.BeginHorizontal();
#if ADMOB_DEPENDENCIES_INSTALLED
            if (IsNetworkReady(MediationProvider.Admob) &&
                GUILayout.Button("AdMob Ad Inspector", _buttonStyle, GUILayout.Height(34f)))
            {
                GoogleMobileAds.Api.MobileAds.OpenAdInspector(error =>
                {
                    string message = error?.GetMessage();
                    if (error != null) PostLog($"Ad Inspector lỗi: {message}", Tone.Error);
                });
            }
#endif
#if MAXSDK_DEPENDENCIES_INSTALLED
            if (IsNetworkReady(MediationProvider.Max) &&
                GUILayout.Button("MAX Debugger", _buttonStyle, GUILayout.Height(34f)))
            {
                MaxSdk.ShowMediationDebugger();
            }
#endif
            GUILayout.EndHorizontal();
        }

#if ADMOB_DEPENDENCIES_INSTALLED || MAXSDK_DEPENDENCIES_INSTALLED
        private static bool IsNetworkReady(MediationProvider provider) =>
            AdsManager.Instance.Networks.TryGetValue(provider, out var network) && network.IsInitialized;
#endif

        private void DrawImpressions()
        {
            if (_impressions.Count == 0)
            {
                GUILayout.Label("Chưa có. Tên mạng hiện khi SDK báo impression có doanh thu (chạy trên máy thật).",
                    _labelStyle);
                return;
            }

            foreach (var impression in _impressions)
            {
                GUILayout.Label(Colorize(impression.Source, Tone.Impression), _bigStyle);
                GUILayout.Label(impression.Detail, _labelStyle);
            }

            if (GUILayout.Button("Xoá danh sách", _buttonStyle, GUILayout.Height(30f))) _impressions.Clear();
        }

        private static string FormatTitle(AdUnitType type)
        {
            switch (type)
            {
                case AdUnitType.RewardedVideo: return "Rewarded";
                case AdUnitType.AppOpen: return "App Open";
                case AdUnitType.NativeAd: return "Native Full";
                case AdUnitType.NativeOverlay: return "Native Overlay";
                default: return type.ToString();
            }
        }

        private string ReadySummary(AdUnitType type)
        {
            if (!_ready.TryGetValue(type, out var byProvider)) return Colorize("chưa init", Tone.Error);
            foreach (var isReady in byProvider.Values)
            {
                if (isReady) return Colorize("SẴN SÀNG", Tone.Success);
            }

            return Colorize("chưa có ad", Tone.Error);
        }

        private void DrawFormat(AdUnitType type)
        {
            DrawPlacementPicker(type);

            if (_ready.TryGetValue(type, out var byProvider))
            {
                GUILayout.BeginHorizontal();
                foreach (var pair in byProvider)
                    GUILayout.Label(Colorize($"{ProviderName(pair.Key)}: {(pair.Value ? "có ad" : "chưa")}",
                        pair.Value ? Tone.Success : Tone.Error), _labelStyle);
                GUILayout.EndHorizontal();
            }

            string lastSource = _lastSource.TryGetValue(type, out var source) ? source : "-";
            GUILayout.Label($"Mạng gần nhất: <b>{lastSource}</b>", _labelStyle);
            if (type == AdUnitType.AppOpen)
                GUILayout.Label("Phải đưa app xuống nền ít nhất 1 lần (trừ khi bật appOpenOnColdStart).", _labelStyle);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("LOAD", _buttonStyle, GUILayout.Height(40f)))
            {
                AddLog($"{type}: gọi load [{_where[type]}]", Tone.Info);
                AdsManager.Instance.LoadAd(type, _where[type]);
            }

            if (GUILayout.Button("SHOW", _primaryStyle, GUILayout.Height(40f))) ShowAd(type);
            if (CanHide(type) && GUILayout.Button("HIDE", _buttonStyle, GUILayout.Height(40f))) HideAd(type);
            GUILayout.EndHorizontal();

            if (type == AdUnitType.NativeAd &&
                GUILayout.Button("Bật/tắt Native Banner UI", _buttonStyle, GUILayout.Height(34f)))
            {
                ToggleNativeBannerUI();
            }
        }

        private void DrawPlacementPicker(AdUnitType type)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label("where", _labelStyle, GUILayout.Width(50f), GUILayout.Height(32f));
            if (GUILayout.Button("<", _buttonStyle, GUILayout.Width(40f), GUILayout.Height(32f))) StepPlacement(type, -1);
            _where[type] = GUILayout.TextField(_where[type], _fieldStyle, GUILayout.Height(32f));
            if (GUILayout.Button(">", _buttonStyle, GUILayout.Width(40f), GUILayout.Height(32f))) StepPlacement(type, 1);
            GUILayout.EndHorizontal();
        }

        private void StepPlacement(AdUnitType type, int step)
        {
            GUIUtility.keyboardControl = 0;
            var list = _placements[type];
            int index = Mathf.Max(0, list.IndexOf(_where[type]));
            _where[type] = list[(index + step + list.Count) % list.Count];
        }

        private void DrawLogs()
        {
            foreach (var entry in _logs) GUILayout.Label(Colorize(entry.Text, entry.Tone), _labelStyle);
            if (GUILayout.Button("Xoá nhật ký", _buttonStyle, GUILayout.Height(30f))) _logs.Clear();
        }

        // ---------------------------------------------------------------- Hành động

        private void ShowAd(AdUnitType type)
        {
            string where = _where[type];
            Action onSuccess = () => PostLog($"{type}: onSuccess [{where}]", Tone.Success);
            Action onFail = () => PostLog($"{type}: onFail [{where}] (chưa có ad hoặc bị rule chặn)", Tone.Error);
            AddLog($"{type}: gọi show [{where}]", Tone.Info);

            switch (type)
            {
                case AdUnitType.Banner:
                    AdsManager.Instance.ShowBanner(where);
                    break;
                case AdUnitType.Interstitial:
                    AdsManager.Instance.ShowInterstitial(where, _currentLevel, onSuccess, onFail);
                    break;
                case AdUnitType.RewardedVideo:
                    AdsManager.Instance.ShowRewardedVideo(where, _currentLevel, onSuccess, onFail);
                    break;
                case AdUnitType.AppOpen:
                    AdsManager.Instance.ShowAppOpenAds(where, onSuccess, onFail);
                    break;
                case AdUnitType.NativeAd:
                    AdsManager.Instance.ShowNativeAd(where, onSuccess, onFail);
                    break;
                case AdUnitType.NativeOverlay:
                    AdsManager.Instance.ShowNativeOverlay(where, null, onSuccess, onFail);
                    break;
            }
        }

        private static bool CanHide(AdUnitType type) =>
            type == AdUnitType.Banner || type == AdUnitType.NativeAd || type == AdUnitType.NativeOverlay;

        private void HideAd(AdUnitType type)
        {
            AddLog($"{type}: gọi hide [{_where[type]}]", Tone.Info);
            if (type == AdUnitType.Banner) AdsManager.Instance.HideBanner(_where[type]);
            else if (type == AdUnitType.NativeAd) AdsManager.Instance.HideNativeAd(_where[type]);
            else AdsManager.Instance.HideNativeOverlay();
        }

        private void ToggleNativeBannerUI()
        {
            _isNativeBannerUIVisible = !_isNativeBannerUIVisible;
            if (_nativeBannerUI == null)
                _nativeBannerUI = RuntimeCollapsibleUI.Create(() => AddLog("Native Banner UI: bấm mũi tên", Tone.Info));
            _nativeBannerUI.SetVisible(_isNativeBannerUIVisible);
        }

        // ---------------------------------------------------------------- Style

        private static string Colorize(string text, Tone tone)
        {
            string color = tone == Tone.Success ? "#6EE787"
                : tone == Tone.Error ? "#FF8A80"
                : tone == Tone.Impression ? "#FFD54F" : "#DDE3EA";
            return $"<color={color}>{text}</color>";
        }

        private void EnsureStyles()
        {
            if (_panelStyle != null) return;

            _panelStyle = new GUIStyle { normal = { background = CreateTexture(new Color(0.07f, 0.09f, 0.12f, 0.94f)) } };
            _headerStyle = new GUIStyle
            {
                normal = { background = CreateTexture(new Color(0.13f, 0.17f, 0.23f, 1f)) },
                padding = new RectOffset(6, 6, 4, 4)
            };
            _labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, richText = true, wordWrap = true };
            _labelStyle.normal.textColor = new Color(0.87f, 0.89f, 0.92f);
            _bigStyle = new GUIStyle(_labelStyle) { fontSize = 19, fontStyle = FontStyle.Bold };
            _titleStyle = new GUIStyle(_labelStyle)
            {
                fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Clip,
                alignment = TextAnchor.MiddleLeft
            };
            _buttonStyle = CreateButtonStyle(new Color(0.25f, 0.31f, 0.39f));
            _primaryStyle = CreateButtonStyle(new Color(0.12f, 0.45f, 0.85f));
            _sectionStyle = CreateButtonStyle(new Color(0.16f, 0.21f, 0.28f));
            _sectionStyle.alignment = TextAnchor.MiddleLeft;
            _sectionStyle.padding = new RectOffset(10, 6, 2, 2);
            _fieldStyle = new GUIStyle(GUI.skin.textField) { fontSize = 14, alignment = TextAnchor.MiddleLeft };
        }

        private GUIStyle CreateButtonStyle(Color color)
        {
            var style = new GUIStyle(GUI.skin.button) { fontSize = 14, richText = true, border = new RectOffset() };
            var normal = CreateTexture(color);
            style.normal.background = style.hover.background = style.focused.background = normal;
            style.active.background = CreateTexture(color * 1.35f);
            style.normal.textColor = style.hover.textColor = style.focused.textColor = style.active.textColor = Color.white;
            return style;
        }

        private Texture2D CreateTexture(Color color)
        {
            var texture = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
            texture.SetPixel(0, 0, color);
            texture.Apply();
            _textures.Add(texture);
            return texture;
        }
    }
}
