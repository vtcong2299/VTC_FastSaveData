#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Vtcong.Core
{
    public static class FastSaveDataEditor
    {
        [MenuItem("Window/Fast Save Data/Inspector", false, 0)]
        private static void OpenInspector() => FastSaveDataWindow.Open();

        [MenuItem("Window/Fast Save Data/Open Save Folder", false, 20)]
        private static void OpenFolder()
        {
            var folder = Path.GetDirectoryName(FastSaveData.FilePath);
            if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
            EditorUtility.RevealInFinder(folder);
        }

        // Ctrl+Shift+Q (macOS: Cmd+Shift+Q): hỏi lại rồi xoá; đang Play thì thoát Play rồi mới xoá
        [MenuItem("Window/Fast Save Data/Clear Data", false, 21)]
        [MenuItem("VTC/Fast Save/Clear Data %#q", false, 80)]
        private static void ClearData()
        {
            var playing = EditorApplication.isPlaying;
            var message = playing ? "Xoá toàn bộ file save và reset dữ liệu local?\nĐang Play: tool sẽ thoát Play rồi mới xoá." : "Xoá toàn bộ file save và reset dữ liệu local?";
            if (!EditorUtility.DisplayDialog("Clear FastSaveData", message, "Clear", "Cancel")) return;
            if (!playing)
            {
                ClearNow();
                return;
            }
            EditorApplication.playModeStateChanged += ClearAfterPlay;
            EditorApplication.isPlaying = false;
        }

        [MenuItem("VTC/Fast Save/Open Save Folder", false, 81)]
        private static void OpenFolderVtc() => OpenFolder();

        [MenuItem("VTC/Fast Save/Inspector", false, 82)]
        private static void OpenInspectorVtc() => OpenInspector();

        // xoá sau khi đã về Edit mode, để game không ghi lại dữ liệu cũ khi thoát
        private static void ClearAfterPlay(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredEditMode) return;
            EditorApplication.playModeStateChanged -= ClearAfterPlay;
            ClearNow();
        }

        // xoá file save, báo trong Console và trên cửa sổ đang focus
        private static void ClearNow()
        {
            FastSaveData.ClearData();
            Debug.Log("<color=cyan><b>[FastSaveData] Đã xoá save data.</b></color>");
            if (EditorWindow.focusedWindow) EditorWindow.focusedWindow.ShowNotification(new GUIContent("Đã xoá save data"));
            FastSaveDataWindow.RepaintIfOpen();
        }

        [MenuItem("Window/Fast Save Data/Create Settings", false, 40)]
        private static void CreateSettings()
        {
            var settings = Resources.Load<FastSaveSettings>(FastSaveSettings.ResourcePath);
            if (settings == null)
            {
                const string folder = "Assets/Resources";
                if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets", "Resources");

                settings = ScriptableObject.CreateInstance<FastSaveSettings>();
                AssetDatabase.CreateAsset(settings, $"{folder}/{FastSaveSettings.ResourcePath}.asset");

                var serialized = new SerializedObject(settings);
                serialized.FindProperty("secret").stringValue = GenerateSecret();
                serialized.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();
                Debug.Log("[FastSaveData] Đã tạo FastSaveSettings với secret ngẫu nhiên. Save cũ vẫn đọc được và sẽ được mã hoá lại ở lần Save sau.");
            }

            Selection.activeObject = settings;
            EditorGUIUtility.PingObject(settings);
        }

        private static string GenerateSecret()
        {
            var bytes = new byte[24];
            using (var random = System.Security.Cryptography.RandomNumberGenerator.Create()) random.GetBytes(bytes);
            return Convert.ToBase64String(bytes);
        }
    }

    /// <summary>
    /// Cửa sổ xem nhanh nội dung file save: key, kiểu, giá trị, dung lượng.
    /// </summary>
    public sealed class FastSaveDataWindow : EditorWindow
    {
        private Vector2 _scroll;
        private string _filter = string.Empty;

        public static void Open() => GetWindow<FastSaveDataWindow>("FastSaveData").Show();

        public static void RepaintIfOpen()
        {
            if (HasOpenInstances<FastSaveDataWindow>()) GetWindow<FastSaveDataWindow>().Repaint();
        }

        private void OnGUI()
        {
            DrawToolbar();
            DrawSummary();
            DrawEntries();
        }

        private void DrawToolbar()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if (GUILayout.Button("Reload", EditorStyles.toolbarButton, GUILayout.Width(60)))
                    FastSaveData.Reload();

                if (GUILayout.Button("Save", EditorStyles.toolbarButton, GUILayout.Width(60)))
                    FastSaveData.Save(true);

                if (GUILayout.Button("Clear", EditorStyles.toolbarButton, GUILayout.Width(60)) &&
                    EditorUtility.DisplayDialog("Clear FastSaveData", "Xoá toàn bộ save?", "Clear", "Cancel"))
                    FastSaveData.ClearData();

                GUILayout.FlexibleSpace();
                _filter = GUILayout.TextField(_filter, EditorStyles.toolbarSearchField, GUILayout.Width(200));
            }
        }

        private static void DrawSummary()
        {
            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("File", FastSaveData.FilePath, EditorStyles.miniLabel);
            EditorGUILayout.LabelField("Dung lượng", $"{FastSaveData.FileSize:N0} bytes   |   {FastSaveData.Count} entry" +
                                                     (FastSaveData.IsDirty ? "   |   chưa lưu" : string.Empty));
            EditorGUILayout.LabelField("Lần load", FastSaveData.LoadStatus.ToString());
            EditorGUILayout.Space(4);
        }

        private void DrawEntries()
        {
            using var scope = new EditorGUILayout.ScrollViewScope(_scroll);
            _scroll = scope.scrollPosition;

            var keys = FastSaveData.GetAllKeys();
            keys.Sort(StringComparer.Ordinal);

            foreach (var key in keys)
            {
                if (!string.IsNullOrEmpty(_filter) &&
                    key.IndexOf(_filter, StringComparison.OrdinalIgnoreCase) < 0) continue;

                var type = FastSaveData.GetValueType(key);
                using (new EditorGUILayout.HorizontalScope("box"))
                {
                    EditorGUILayout.LabelField(key, EditorStyles.boldLabel, GUILayout.Width(160));
                    EditorGUILayout.LabelField(type == null ? "null" : Pretty(type), GUILayout.Width(150));
                    EditorGUILayout.LabelField(Preview(FastSaveData.Get<object>(key)));
                    if (GUILayout.Button("X", GUILayout.Width(22))) FastSaveData.DeleteKey(key);
                }
            }

            if (keys.Count == 0) EditorGUILayout.HelpBox("Chưa có dữ liệu.", MessageType.Info);
        }

        private static string Pretty(Type type)
        {
            if (!type.IsGenericType) return type.Name;
            var arguments = type.GetGenericArguments();
            var names = new string[arguments.Length];
            for (var i = 0; i < arguments.Length; i++) names[i] = Pretty(arguments[i]);
            return $"{type.Name.Split('`')[0]}<{string.Join(", ", names)}>";
        }

        private static string Preview(object value)
        {
            switch (value)
            {
                case null: return "null";
                case string text: return text.Length > 64 ? text.Substring(0, 64) + "…" : text;
                case byte[] bytes: return $"byte[{bytes.Length}]";
                case IDictionary map: return $"{map.Count} cặp";
                case IList list:
                {
                    var items = new List<string>();
                    for (var i = 0; i < list.Count && i < 6; i++) items.Add(list[i]?.ToString() ?? "null");
                    return $"[{string.Join(", ", items)}{(list.Count > 6 ? ", …" : string.Empty)}] ({list.Count})";
                }
                default:
                    return value.GetType().IsPrimitive || value is ValueType
                        ? value.ToString()
                        : JsonPreview(value);
            }
        }

        private static string JsonPreview(object value)
        {
            try
            {
                var json = JsonUtility.ToJson(value);
                return string.IsNullOrEmpty(json) || json == "{}" ? value.ToString() : json;
            }
            catch
            {
                return value.ToString();
            }
        }
    }
}
#endif
