using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace GameUp.SDK.Editor.Setup
{
    // ==========================================
    // MEDIATION PRIORITY TAB -> GameUpAdsConfig.mediationMode + keepAdmobNative + mediationPriority + cài đặt chung (appOpenOnColdStart, nativeCtaClickRate)
    // Thứ tự trong danh sách = thứ tự waterfall lúc runtime (xem AdsManager.GetAvailableProvider).
    // ==========================================
    public class MediationPrioritySetupTab : AdsConfigTabBase
    {
        private static readonly string[] ModeLabels = { "Nhiều mạng (waterfall)", "Chỉ một mạng" };

        private const string KeepAdmobNativeLabel = "Giữ AdMob cho quảng cáo native";

        public override string Title => Installer.GameUpDependenciesWindow.SetupPriorityTabTitle;

        protected override void DrawHeader()
        {
            // Bỏ platform selector của AdsConfigTabBase: thứ tự ưu tiên dùng chung cho mọi platform.
            EditorGUILayout.LabelField(Title, EditorStyles.boldLabel);
            EditorGUILayout.Space();
        }

        protected override void DrawSection(SerializedObject so)
        {
            NetworkEditorUI.DrawGeneralSection(so);
            EditorGUILayout.Space();

            var listProp = so.FindProperty("mediationPriority");
            var modeProp = so.FindProperty("mediationMode");
            if (listProp == null || modeProp == null) return;

            SyncWithInstalledNetworks(listProp);

            if (listProp.arraySize == 0)
            {
                EditorGUILayout.LabelField("Mạng quảng cáo", EditorStyles.boldLabel);
                EditorGUILayout.HelpBox(
                    "Chưa cài SDK mạng quảng cáo nào. Cài ở GameUp → SDK → Setup Dependencies (mặc định AdMob).",
                    MessageType.Warning);
                return;
            }

            if (listProp.arraySize == 1)
            {
                EditorGUILayout.LabelField("Mạng quảng cáo", EditorStyles.boldLabel);
                EditorGUILayout.HelpBox(
                    $"Đang dùng một mạng quảng cáo: {GetProvider(listProp, 0)}. Muốn chạy thêm MAX / LevelPlay / AdMob, " +
                    "cài ở GameUp → SDK → Setup Dependencies (mục \"Mạng quảng cáo bổ sung\") — mạng mới tự xuất hiện ở đây.",
                    MessageType.Info);
                return;
            }

            DrawModeSelector(modeProp);
            GUILayout.Space(6);

            if ((MediationMode)modeProp.enumValueIndex == MediationMode.Single)
                DrawSingleNetwork(so, listProp);
            else
                DrawWaterfallOrder(listProp);
        }

        private static void DrawModeSelector(SerializedProperty modeProp)
        {
            EditorGUILayout.LabelField("Cách dùng mạng quảng cáo", EditorStyles.boldLabel);
            int selected = GUILayout.Toolbar(modeProp.enumValueIndex, ModeLabels, GUILayout.Height(24));
            if (selected != modeProp.enumValueIndex) modeProp.enumValueIndex = selected;
        }

        private static void DrawSingleNetwork(SerializedObject so, SerializedProperty listProp)
        {
            var installed = new MediationProvider[listProp.arraySize];
            var labels = new string[listProp.arraySize];
            for (int i = 0; i < installed.Length; i++)
            {
                installed[i] = GetProvider(listProp, i);
                labels[i] = installed[i].ToString();
            }

            int picked = EditorGUILayout.Popup("Mạng quảng cáo dùng", 0, labels);
            if (picked > 0) listProp.MoveArrayElement(picked, 0);

            var chosen = GetProvider(listProp, 0);
            bool keepsAdmobNative = DrawKeepAdmobNative(so, chosen, installed);
            EditorGUILayout.HelpBox(
                keepsAdmobNative
                    ? $"{chosen} tải và hiện mọi quảng cáo, trừ native do AdMob tải. ID inter / rewarded / banner / App Open của " +
                      "AdMob bị bỏ qua, không gửi request."
                    : $"Chỉ {chosen} tải và hiện quảng cáo. Mạng khác không init nên không gửi request nào. " +
                      "SDK AdMob vẫn giữ trong project để hiện CMP/GDPR — đừng gỡ AdMob.",
                MessageType.Info);

            if (chosen == MediationProvider.Max && !keepsAdmobNative) DrawAdMobAdapterCleanup();

            var unused = FindFormatsOnlyOnOtherNetworks(so.targetObject as GameUpAdsConfig, chosen, installed, keepsAdmobNative);
            if (unused.Count > 0)
            {
                EditorGUILayout.HelpBox(
                    $"Các format sau chỉ có ID ở mạng khác nên sẽ KHÔNG hiện: {string.Join(", ", unused)}. " +
                    $"Điền ID cho {chosen}, bật \"{KeepAdmobNativeLabel}\" (nếu là native AdMob) hoặc chuyển sang Waterfall.",
                    MessageType.Warning);
            }
        }

        /// <summary>Ô chọn giữ AdMob cho native; chỉ hiện khi AdMob đã cài và không phải mạng chính. Trả về trạng thái đang có tác dụng.</summary>
        private static bool DrawKeepAdmobNative(SerializedObject so, MediationProvider chosen, MediationProvider[] installed)
        {
            var keepProp = so.FindProperty("keepAdmobNative");
            if (keepProp == null || chosen == MediationProvider.Admob || Array.IndexOf(installed, MediationProvider.Admob) < 0)
                return false;

            keepProp.boolValue = EditorGUILayout.ToggleLeft(KeepAdmobNativeLabel, keepProp.boolValue);
            return keepProp.boolValue;
        }

        /// <summary>Chỉ dùng MAX thì adapter mediation của AdMob không bao giờ chạy — yêu cầu gỡ để build nhẹ hơn.</summary>
        private static void DrawAdMobAdapterCleanup()
        {
            var adapters = Installer.GameUpDependenciesWindow.GetInstalledAdMobAdapterNames();
            if (adapters.Count == 0) return;

            EditorGUILayout.HelpBox(
                $"Còn {adapters.Count} adapter mediation của AdMob ({string.Join(", ", adapters)}) nhưng AdMob không tải ad nữa — " +
                "gỡ để build nhẹ hơn. Bấm Lưu cấu hình trước, rồi gỡ.",
                MessageType.Warning);
            if (GUILayout.Button($"Gỡ {adapters.Count} adapter AdMob"))
                EditorApplication.delayCall += Installer.GameUpDependenciesWindow.ConfirmAndRemoveAllAdMobAdapters;
        }

        private static void DrawWaterfallOrder(SerializedProperty listProp)
        {
            EditorGUILayout.HelpBox(
                "Mạng ở trên cùng được thử trước; nếu không có ad sẵn sàng, SDK tự rớt xuống mạng kế tiếp. " +
                "Mỗi mạng đều tự tải sẵn ad, nên cùng một format bị request ở mọi mạng — chọn \"Chỉ một mạng\" để tránh.\n" +
                "Danh sách chỉ hiện các mạng đã cài SDK. Mạng mới cài tự được thêm vào cuối.",
                MessageType.Info);
            GUILayout.Space(6);

            for (int i = 0; i < listProp.arraySize; i++)
            {
                var provider = GetProvider(listProp, i);

                EditorGUILayout.BeginHorizontal("box");
                GUILayout.Label($"{i + 1}.", GUILayout.Width(20));
                GUILayout.Label(provider.ToString(), EditorStyles.boldLabel, GUILayout.Width(120));
                GUILayout.FlexibleSpace();

                using (new EditorGUI.DisabledScope(i == 0))
                {
                    if (GUILayout.Button("▲", GUILayout.Width(26))) listProp.MoveArrayElement(i, i - 1);
                }
                using (new EditorGUI.DisabledScope(i == listProp.arraySize - 1))
                {
                    if (GUILayout.Button("▼", GUILayout.Width(26))) listProp.MoveArrayElement(i, i + 1);
                }
                EditorGUILayout.EndHorizontal();
            }
        }

        /// <summary>Format có ID ở một mạng khác đã cài nhưng mạng được chọn lại không có — ở chế độ Single sẽ không hiện được.</summary>
        private static List<string> FindFormatsOnlyOnOtherNetworks(GameUpAdsConfig config, MediationProvider chosen,
            MediationProvider[] installed, bool keepsAdmobNative)
        {
            var result = new List<string>();
            var chosenUnits = GetUnits(config, chosen);
            if (chosenUnits == null) return result;

            foreach (AdUnitType type in Enum.GetValues(typeof(AdUnitType)))
            {
                if (HasAnyId(chosenUnits.Get(type))) continue;
                if (keepsAdmobNative && (type == AdUnitType.NativeAd || type == AdUnitType.NativeOverlay)) continue;
                foreach (var other in installed)
                {
                    if (other == chosen || !HasAnyId(GetUnits(config, other)?.Get(type))) continue;
                    result.Add($"{type} ({other})");
                    break;
                }
            }
            return result;
        }

        private static AdUnitConfigSet GetUnits(GameUpAdsConfig config, MediationProvider provider)
        {
            if (config == null) return null;
            switch (provider)
            {
                case MediationProvider.Admob: return config.admob.units;
                case MediationProvider.Max: return config.max.units;
                case MediationProvider.IronSource: return config.ironSource.units;
                default: return null;
            }
        }

        private static bool HasAnyId(AdUnitConfig unit)
        {
            if (unit == null) return false;
            bool hasDefault = !string.IsNullOrWhiteSpace(unit.defaultIdAndroid_High)
                              || !string.IsNullOrWhiteSpace(unit.defaultIdAndroid_Medium)
                              || !string.IsNullOrWhiteSpace(unit.defaultIdAndroid_All)
                              || !string.IsNullOrWhiteSpace(unit.defaultIdIOS_High)
                              || !string.IsNullOrWhiteSpace(unit.defaultIdIOS_Medium)
                              || !string.IsNullOrWhiteSpace(unit.defaultIdIOS_All);
            return hasDefault
                   || unit.placementsAndroid.Exists(p => p != null && p.HasAnyId())
                   || unit.placementsIOS.Exists(p => p != null && p.HasAnyId());
        }

        private static MediationProvider GetProvider(SerializedProperty listProp, int index) =>
            (MediationProvider)listProp.GetArrayElementAtIndex(index).intValue;

        /// <summary>
        /// Ép danh sách khớp CHÍNH XÁC các mạng đã cài SDK theo cùng luật với runtime (<see cref="MediationPriority.Resolve"/>):
        /// bỏ None/trùng/mạng đã gỡ SDK, thêm mạng vừa cài vào cuối, giữ nguyên thứ tự người dùng đã sắp cho phần còn lại.
        /// </summary>
        private static void SyncWithInstalledNetworks(SerializedProperty listProp)
        {
            var saved = new List<MediationProvider>(listProp.arraySize);
            for (int i = 0; i < listProp.arraySize; i++)
                saved.Add((MediationProvider)listProp.GetArrayElementAtIndex(i).intValue);

            var ordered = MediationPriority.Resolve(saved);

            bool changed = saved.Count != ordered.Count;
            for (int i = 0; !changed && i < ordered.Count; i++)
                changed = saved[i] != ordered[i];
            if (!changed) return;

            listProp.arraySize = ordered.Count;
            for (int i = 0; i < ordered.Count; i++)
                listProp.GetArrayElementAtIndex(i).intValue = (int)ordered[i];
        }
    }
}
