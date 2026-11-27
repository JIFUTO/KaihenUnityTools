using UnityEditor;
using UnityEngine;

namespace KaihenUnityTools
{
    /// <summary>
    /// ツールの設定値。EditorPrefs（PC 単位）に保存する。
    /// 描画のたびに EditorPrefs を読まないよう、初回に読み込んだ値をキャッシュして使う。
    /// </summary>
    internal static class KaihenSettings
    {
        internal const string DisplayName = "改変Unity便利ツール";
        internal const string PreferencesPath = "Preferences/" + DisplayName;
        internal const string MenuRoot = "Tools/" + DisplayName + "/";

        internal static readonly Color DefaultImportColor = new Color(1f, 0.55f, 0.1f, 0.35f);
        internal static readonly Color DefaultEditorOnlyColor = new Color(0.78f, 0.16f, 0.16f, 1f);

        const string KeyPrefix = "KaihenUnityTools.";
        const string KeyImportEnabled = KeyPrefix + "ImportHighlight.Enabled";
        const string KeyImportColor = KeyPrefix + "ImportHighlight.Color";
        const string KeyHierarchyEnabled = KeyPrefix + "Hierarchy.Enabled";
        const string KeyAdjustFaceEmo = KeyPrefix + "Hierarchy.AdjustFaceEmoIcon";
        const string KeyEditorOnlyColor = KeyPrefix + "Hierarchy.EditorOnlyColor";

        static bool s_loaded;
        static bool s_importEnabled;
        static Color s_importColor;
        static bool s_hierarchyEnabled;
        static bool s_adjustFaceEmo;
        static Color s_editorOnlyColor;

        internal static bool ImportHighlightEnabled
        {
            get { EnsureLoaded(); return s_importEnabled; }
            set { EnsureLoaded(); s_importEnabled = value; EditorPrefs.SetBool(KeyImportEnabled, value); }
        }

        internal static Color ImportHighlightColor
        {
            get { EnsureLoaded(); return s_importColor; }
            set { EnsureLoaded(); s_importColor = value; SaveColor(KeyImportColor, value); }
        }

        internal static bool HierarchyEnabled
        {
            get { EnsureLoaded(); return s_hierarchyEnabled; }
            set { EnsureLoaded(); s_hierarchyEnabled = value; EditorPrefs.SetBool(KeyHierarchyEnabled, value); }
        }

        internal static bool AdjustFaceEmoIcon
        {
            get { EnsureLoaded(); return s_adjustFaceEmo; }
            set { EnsureLoaded(); s_adjustFaceEmo = value; EditorPrefs.SetBool(KeyAdjustFaceEmo, value); }
        }

        internal static Color EditorOnlyColor
        {
            get { EnsureLoaded(); return s_editorOnlyColor; }
            set { EnsureLoaded(); s_editorOnlyColor = value; SaveColor(KeyEditorOnlyColor, value); }
        }

        static void EnsureLoaded()
        {
            if (s_loaded) return;
            s_loaded = true;

            s_importEnabled = EditorPrefs.GetBool(KeyImportEnabled, true);
            s_importColor = LoadColor(KeyImportColor, DefaultImportColor);
            s_hierarchyEnabled = EditorPrefs.GetBool(KeyHierarchyEnabled, true);
            s_adjustFaceEmo = EditorPrefs.GetBool(KeyAdjustFaceEmo, true);
            s_editorOnlyColor = LoadColor(KeyEditorOnlyColor, DefaultEditorOnlyColor);
        }

        static Color LoadColor(string key, Color fallback)
        {
            var html = EditorPrefs.GetString(key, string.Empty);
            return !string.IsNullOrEmpty(html) && ColorUtility.TryParseHtmlString("#" + html, out var color)
                ? color
                : fallback;
        }

        static void SaveColor(string key, Color color) =>
            EditorPrefs.SetString(key, ColorUtility.ToHtmlStringRGBA(color));
    }
}
