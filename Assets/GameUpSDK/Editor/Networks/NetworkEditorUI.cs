using GameUp.SDK;
using UnityEditor;
using UnityEngine;

namespace GameUp.SDK.Editor.Setup
{
    public enum AdMobIdEditorPlatform
    {
        Android,
        IOS
    }

    /// <summary>
    /// Vẽ UI cấu hình quảng cáo trực tiếp trên SerializedProperty của GameUpAdsConfig.
    /// Không có lớp dữ liệu trung gian ⇒ không cần Load/Save thủ công, có sẵn Undo và
    /// đánh dấu dirty, và mọi field đều được kiểm tra ở thời điểm biên dịch.
    /// </summary>
    public static class NetworkEditorUI
    {
        private static readonly GUIContent BannerPositionLabel =
            new GUIContent("Vị trí", "Top = trên cùng. Bottom / None = dưới cùng.");

        public static AdMobIdEditorPlatform DefaultPlatform =>
            EditorUserBuildSettings.activeBuildTarget == BuildTarget.iOS
                ? AdMobIdEditorPlatform.IOS
                : AdMobIdEditorPlatform.Android;

        public static AdMobIdEditorPlatform DrawPlatformSelector(AdMobIdEditorPlatform platform)
        {
            return (AdMobIdEditorPlatform)EditorGUILayout.EnumPopup(
                new GUIContent("Platform đang sửa", "Chỉ đổi bộ ID đang hiển thị, không ảnh hưởng build target."),
                platform);
        }

        // =====================================================================
        // SECTIONS
        // =====================================================================

        /// <summary>Thông số dùng chung cho mọi mạng (không theo platform / mediation).</summary>
        public static void DrawGeneralSection(SerializedObject config)
        {
            if (config == null) return;

            EditorGUILayout.LabelField("Cài đặt chung", EditorStyles.boldLabel);
            // Label dài hơn labelWidth mặc định của cửa sổ Setup ⇒ nới ra để không bị cắt chữ.
            var previousLabelWidth = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = 240f;

            EditorGUILayout.BeginVertical("box");
            DrawColdStartToggle(config);
            var ctaClickRate = config.FindProperty("nativeCtaClickRate");
            EditorGUILayout.PropertyField(ctaClickRate,
                new GUIContent("Native CTA Click Rate (%)",
                    "Tỉ lệ biến toàn bộ vùng Native Ad thành CTA. Remote Config native_cta_click_rate ghi đè giá trị này."));
            DrawCtaClickRateWarning(ctaClickRate.intValue > 0);
            EditorGUILayout.EndVertical();

            EditorGUIUtility.labelWidth = previousLabelWidth;
        }

        /// <summary>Phủ view trong suốt lên cả native ad thì bấm X cũng thành click quảng cáo: AdMob coi là click không hợp lệ.</summary>
        public static void DrawCtaClickRateWarning(bool isTrapEnabled)
        {
            if (!isTrapEnabled) return;
            EditorGUILayout.HelpBox(
                "Lớn hơn 0 là ép người chơi bấm nhầm vào quảng cáo, vi phạm chính sách AdMob và có thể bị khoá tài khoản. Nên để 0.",
                MessageType.Error);
        }

        public static void DrawAdmobSection(SerializedProperty admob, AdMobIdEditorPlatform platform)
        {
            if (admob == null) return;

            EditorGUILayout.LabelField("Google Mobile Ads App ID", EditorStyles.boldLabel);
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.PropertyField(admob.FindPropertyRelative("appIdAndroid"), new GUIContent("Android App ID"));
            EditorGUILayout.PropertyField(admob.FindPropertyRelative("appIdIOS"), new GUIContent("iOS App ID"));
            EditorGUILayout.HelpBox("App ID được ghi sang GoogleMobileAdsSettings.asset khi bấm Save Configuration.", MessageType.None);
            EditorGUILayout.EndVertical();

            EditorGUILayout.Space();
            DrawStringList(admob.FindPropertyRelative("testDevices"), "Test Devices", "+ Add Device");
            EditorGUILayout.PropertyField(admob.FindPropertyRelative("showMediationInspector"), new GUIContent("Show Ad Inspector (debug)"));

            EditorGUILayout.Space();
            DrawAdmobUnitSet(admob.FindPropertyRelative("units"), platform);
            DrawAdUnitConfig(admob.FindPropertyRelative("units").FindPropertyRelative("nativeOverlay"),
                "Native Overlay (AdMob Unity API)", AdUnitType.NativeOverlay, platform);
            EditorGUILayout.PropertyField(admob.FindPropertyRelative("nativeOverlayOptions"), true);
        }

        public static void DrawMaxSection(SerializedProperty max, AdMobIdEditorPlatform platform)
        {
            if (max == null) return;

            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.PropertyField(max.FindPropertyRelative("sdkKey"), new GUIContent("SDK Key"));
            EditorGUILayout.HelpBox("SDK Key và AdMob App ID được ghi sang AppLovinSettings.asset khi bấm Save Configuration và trước khi build.", MessageType.None);
            EditorGUILayout.PropertyField(max.FindPropertyRelative("showMediationDebugger"), new GUIContent("Show Mediation Debugger (debug)"));
            EditorGUILayout.PropertyField(max.FindPropertyRelative("verboseLogging"), new GUIContent("Verbose Logging (debug)"));
            EditorGUILayout.PropertyField(max.FindPropertyRelative("preloadStaggerSeconds"), new GUIContent("Preload Stagger (giây)"));
            EditorGUILayout.PropertyField(max.FindPropertyRelative("bannerBackgroundColor"), new GUIContent("Banner Background"));
            EditorGUILayout.PropertyField(max.FindPropertyRelative("trackPurchasesToAppLovin"), new GUIContent("Gửi IAP thẳng cho AppLovin"));
            EditorGUILayout.HelpBox(
                "Campaign AppLovin nên lấy doanh thu IAP qua MMP: trên AppsFlyer / Adjust bật partner AppLovin và chuyển event mua (kèm giá trị). " +
                "Chỉ bật ô trên khi không đi qua MMP — bật cả hai là đếm đôi. Android: nhập Google Public Key trên dashboard AppLovin để xác thực hoá đơn.",
                MessageType.None);
            EditorGUILayout.EndVertical();

            EditorGUILayout.Space();
            DrawStringList(max.FindPropertyRelative("testDevices"), "Test Devices (GAID / IDFA)", "+ Add Device");

            var units = max.FindPropertyRelative("units");
            DrawAdUnitConfig(units.FindPropertyRelative("banner"), "Banner / MREC Configuration", AdUnitType.Banner, platform, isAdmob: false);
            DrawAdUnitConfig(units.FindPropertyRelative("interstitial"), "Interstitial Configuration", AdUnitType.Interstitial, platform);
            DrawAdUnitConfig(units.FindPropertyRelative("rewarded"), "Rewarded Configuration", AdUnitType.RewardedVideo, platform);
            DrawAppOpenConfig(units, platform);
            EditorGUILayout.HelpBox(
                "MAX trong SDK này gồm: Banner, MREC (chọn Banner Size = MediumRectangle), Interstitial, Rewarded, App Open. " +
                "Chưa có Native Ad của MAX — cần native thì cấu hình ở tab AdMob.", MessageType.None);
        }

        /// <summary>Ad unit App Open kèm điều kiện hiện: thiếu lệnh gọi từ game thì có ID cũng không bao giờ thấy ad.</summary>
        private static void DrawAppOpenConfig(SerializedProperty units, AdMobIdEditorPlatform platform)
        {
            DrawAdUnitConfig(units.FindPropertyRelative("appOpen"), "App Open Configuration", AdUnitType.AppOpen, platform);
            DrawColdStartToggle(units.serializedObject);
            EditorGUILayout.HelpBox(
                "SDK tự NẠP App Open nhưng game phải gọi HIỆN: AdsManager.Instance.ShowAppOpenAds(\"resume\") trong OnApplicationPause(false), " +
                "và sau màn loading nếu bật cold start. SDK tự chặn khi đang có ad khác hoặc đã mua Remove Ads. " +
                "Nên thêm CrossFormatCooldownCondition để App Open không hiện ngay sau Interstitial / Rewarded.", MessageType.Info);
            EditorGUILayout.Space();
        }

        private static void DrawColdStartToggle(SerializedObject config)
        {
            var coldStart = config.FindProperty("appOpenOnColdStart");
            if (coldStart == null) return;

            // Label dài hơn labelWidth mặc định của cửa sổ Setup ⇒ nới ra để không bị cắt chữ.
            float previousLabelWidth = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = 240f;
            EditorGUILayout.PropertyField(coldStart,
                new GUIContent("App Open lúc mở app (cold start)",
                    "Dùng chung cho mọi mạng. Bật = AOA được hiện ngay lần mở app đầu tiên. Tắt = AOA chỉ hiện khi user quay lại app từ nền."));
            EditorGUIUtility.labelWidth = previousLabelWidth;
        }

        public static void DrawIronSourceSection(SerializedProperty ironSource, AdMobIdEditorPlatform platform)
        {
            if (ironSource == null) return;

            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.PropertyField(ironSource.FindPropertyRelative("appKey"), new GUIContent("LevelPlay App Key"));
            EditorGUILayout.EndVertical();

            EditorGUILayout.Space();
            var units = ironSource.FindPropertyRelative("units");
            DrawAdUnitConfig(units.FindPropertyRelative("banner"), "Banner Configuration", AdUnitType.Banner, platform, isAdmob: false);
            DrawAdUnitConfig(units.FindPropertyRelative("interstitial"), "Interstitial Configuration", AdUnitType.Interstitial, platform);
            DrawAdUnitConfig(units.FindPropertyRelative("rewarded"), "Rewarded Configuration", AdUnitType.RewardedVideo, platform);
        }

        private static void DrawAdmobUnitSet(SerializedProperty units, AdMobIdEditorPlatform platform)
        {
            if (units == null) return;

            DrawAdUnitConfig(units.FindPropertyRelative("banner"), "Banner Configuration", AdUnitType.Banner, platform);
            DrawAdUnitConfig(units.FindPropertyRelative("interstitial"), "Interstitial Configuration", AdUnitType.Interstitial, platform);
            DrawAdUnitConfig(units.FindPropertyRelative("rewarded"), "Rewarded Configuration", AdUnitType.RewardedVideo, platform);
            DrawAppOpenConfig(units, platform);
            DrawAdUnitConfig(units.FindPropertyRelative("nativeAd"), "Native Ad Configuration", AdUnitType.NativeAd, platform);
        }

        // =====================================================================
        // MỘT AD UNIT CONFIG
        // =====================================================================

        /// <param name="isAdmob">false: ẩn lựa chọn chỉ AdMob có (native overlay, collapsible) — mạng khác chỉ đọc vị trí Top/Bottom.</param>
        public static void DrawAdUnitConfig(SerializedProperty config, string label, AdUnitType adType, AdMobIdEditorPlatform platform,
            bool isAdmob = true)
        {
            if (config == null) return;

            bool isAndroid = platform == AdMobIdEditorPlatform.Android;
            var waterfall = config.FindPropertyRelative("enableWaterfallFloor");
            var useMulti = config.FindPropertyRelative("useMultiAdUnitIds");

            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField(label, EditorStyles.boldLabel);

            if (adType == AdUnitType.Banner)
            {
                waterfall.boolValue = false; // Banner không chạy waterfall floor
            }
            else
            {
                EditorGUILayout.PropertyField(waterfall,
                    new GUIContent("Enable Waterfall Floor", "Bật để dùng 3 ID (High → Medium → All). Tắt để dùng 1 ID tiêu chuẩn."));
            }

            EditorGUILayout.PropertyField(useMulti,
                new GUIContent("Use Multi IDs", "Bật để mỗi placement (where) có ID riêng."));
            EditorGUILayout.Space(4);

            if (useMulti.boolValue)
            {
                var placements = config.FindPropertyRelative(isAndroid ? "placementsAndroid" : "placementsIOS");
                DrawPlacementList(placements, adType, waterfall.boolValue, isAdmob);
            }
            else
            {
                EditorGUILayout.LabelField("Default IDs", EditorStyles.boldLabel);
                string suffix = isAndroid ? "Android" : "IOS";
                if (waterfall.boolValue)
                {
                    EditorGUILayout.PropertyField(config.FindPropertyRelative($"defaultId{suffix}_High"), new GUIContent("High Floor ID"));
                    EditorGUILayout.PropertyField(config.FindPropertyRelative($"defaultId{suffix}_Medium"), new GUIContent("Medium Floor ID"));
                    EditorGUILayout.PropertyField(config.FindPropertyRelative($"defaultId{suffix}_All"), new GUIContent("All (Base) ID"));
                }
                else
                {
                    EditorGUILayout.PropertyField(config.FindPropertyRelative($"defaultId{suffix}_All"), new GUIContent("Ad Unit ID"));
                }

                if (adType == AdUnitType.Banner)
                {
                    EditorGUILayout.Space();
                    if (isAdmob) EditorGUILayout.PropertyField(config.FindPropertyRelative("defaultBannerFormat"), new GUIContent("Banner Format"));
                    EditorGUILayout.PropertyField(config.FindPropertyRelative("defaultBannerSize"), new GUIContent("Banner Size"));
                    EditorGUILayout.PropertyField(config.FindPropertyRelative("defaultCollapsible"),
                        isAdmob ? new GUIContent("Collapsible") : BannerPositionLabel);
                }
            }

            EditorGUILayout.EndVertical();
            EditorGUILayout.Space();
        }

        private static void DrawPlacementList(SerializedProperty placements, AdUnitType adType, bool isWaterfallEnabled, bool isAdmob)
        {
            if (placements == null) return;

            int removeAt = -1;
            for (int i = 0; i < placements.arraySize; i++)
            {
                var element = placements.GetArrayElementAtIndex(i);

                EditorGUILayout.BeginVertical(EditorStyles.helpBox);

                EditorGUILayout.BeginHorizontal();
                GUILayout.Label("Where (Placement):", GUILayout.Width(115));
                EditorGUILayout.PropertyField(element.FindPropertyRelative("where"), GUIContent.none);
                if (GUILayout.Button("X", GUILayout.Width(24))) removeAt = i;
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.Space(2);
                EditorGUI.indentLevel++;
                if (isWaterfallEnabled)
                {
                    EditorGUILayout.PropertyField(element.FindPropertyRelative("idHigh"), new GUIContent("High Floor ID"));
                    EditorGUILayout.PropertyField(element.FindPropertyRelative("idMedium"), new GUIContent("Medium Floor ID"));
                    EditorGUILayout.PropertyField(element.FindPropertyRelative("idAll"), new GUIContent("All (Base) ID"));
                }
                else
                {
                    EditorGUILayout.PropertyField(element.FindPropertyRelative("idAll"), new GUIContent("Ad Unit ID"));
                }
                EditorGUI.indentLevel--;

                if (adType == AdUnitType.Banner)
                {
                    EditorGUILayout.Space(4);
                    EditorGUILayout.BeginHorizontal();
                    GUILayout.Space(15);
                    if (isAdmob)
                    {
                        GUILayout.Label("↳ Format:", EditorStyles.miniLabel, GUILayout.Width(50));
                        EditorGUILayout.PropertyField(element.FindPropertyRelative("bannerFormat"), GUIContent.none, GUILayout.Width(95));
                    }
                    GUILayout.Label("Size:", EditorStyles.miniLabel, GUILayout.Width(30));
                    EditorGUILayout.PropertyField(element.FindPropertyRelative("bannerSize"), GUIContent.none, GUILayout.Width(85));
                    GUILayout.Label(isAdmob ? "Collapsible:" : "Vị trí:", EditorStyles.miniLabel, GUILayout.Width(65));
                    EditorGUILayout.PropertyField(element.FindPropertyRelative("collapsible"), GUIContent.none, GUILayout.Width(70));
                    EditorGUILayout.EndHorizontal();
                }

                EditorGUILayout.EndVertical();
                EditorGUILayout.Space(2);
            }

            if (removeAt >= 0) placements.DeleteArrayElementAtIndex(removeAt);

            if (GUILayout.Button($"+ Add {adType} Placement"))
            {
                placements.arraySize++;
                var added = placements.GetArrayElementAtIndex(placements.arraySize - 1);
                added.FindPropertyRelative("where").stringValue = "new_placement";
                added.FindPropertyRelative("idHigh").stringValue = "";
                added.FindPropertyRelative("idMedium").stringValue = "";
                added.FindPropertyRelative("idAll").stringValue = "";
                added.FindPropertyRelative("bannerFormat").enumValueIndex = (int)BannerFormatType.StandardBanner;
                added.FindPropertyRelative("bannerSize").enumValueIndex = (int)BannerSize.Adaptive;
                added.FindPropertyRelative("collapsible").enumValueIndex = (int)CollapsibleBannerPlacement.None;
            }
        }

        // =====================================================================
        // TIỆN ÍCH
        // =====================================================================

        public static void DrawStringList(SerializedProperty listProp, string label, string addLabel)
        {
            if (listProp == null) return;

            EditorGUILayout.LabelField(label, EditorStyles.boldLabel);
            EditorGUI.indentLevel++;

            int removeAt = -1;
            for (int i = 0; i < listProp.arraySize; i++)
            {
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.PropertyField(listProp.GetArrayElementAtIndex(i), GUIContent.none);
                if (GUILayout.Button("-", GUILayout.Width(24))) removeAt = i;
                EditorGUILayout.EndHorizontal();
            }
            if (removeAt >= 0) listProp.DeleteArrayElementAtIndex(removeAt);

            if (GUILayout.Button(addLabel, GUILayout.Width(120)))
            {
                listProp.arraySize++;
                listProp.GetArrayElementAtIndex(listProp.arraySize - 1).stringValue = "";
            }

            EditorGUI.indentLevel--;
            EditorGUILayout.Space();
        }
    }
}
