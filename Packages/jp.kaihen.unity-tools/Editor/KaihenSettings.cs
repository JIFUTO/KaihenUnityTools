using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace KaihenUnityTools
{
    /// <summary>
    /// 設定値。EditorPrefs への読み書きは変更時だけにして、描画中は static フィールドを読むだけにする。
    /// </summary>
    internal static class KaihenSettings
    {
        internal const string DisplayName = "改変Unity便利ツール";
        internal const string PreferencesPath = "Preferences/" + DisplayName;
        internal const string MenuRoot = "Tools/" + DisplayName + "/";

        const string Prefix = "KaihenUnityTools.";
        const string KeyImportEnabled = Prefix + "ImportHighlight.Enabled";
        const string KeyImportColor = Prefix + "ImportHighlight.Color";
        const string KeyHierarchyEnabled = Prefix + "Hierarchy.Enabled";
        const string KeyAdjustFaceEmo = Prefix + "Hierarchy.AdjustFaceEmoIcon";
        const string KeyEditorOnlyColor = Prefix + "Hierarchy.EditorOnlyColor";

        internal static readonly Color DefaultEditorOnlyColor = new Color(0.78f, 0.16f, 0.16f, 1f);

        internal static readonly Color DefaultImportColor = new Color(1f, 0.55f, 0.1f, 0.35f);

        static bool s_loaded;
        static bool s_importEnabled;
        static Color s_importColor;
        static bool s_hierarchyEnabled;
        static bool s_adjustFaceEmo;
        static Color s_editorOnlyColor;

        static void EnsureLoaded()
        {
            if (s_loaded) return;
            s_loaded = true;
            s_adjustFaceEmo = EditorPrefs.GetBool(KeyAdjustFaceEmo, true);
            s_editorOnlyColor = DefaultEditorOnlyColor;
            var eoHtml = EditorPrefs.GetString(KeyEditorOnlyColor, string.Empty);
            if (!string.IsNullOrEmpty(eoHtml) && ColorUtility.TryParseHtmlString("#" + eoHtml, out var eoParsed))
                s_editorOnlyColor = eoParsed;
            s_importEnabled = EditorPrefs.GetBool(KeyImportEnabled, true);
            s_hierarchyEnabled = EditorPrefs.GetBool(KeyHierarchyEnabled, true);
            s_importColor = DefaultImportColor;
            var html = EditorPrefs.GetString(KeyImportColor, string.Empty);
            if (!string.IsNullOrEmpty(html) && ColorUtility.TryParseHtmlString("#" + html, out var parsed))
                s_importColor = parsed;
        }

        internal static bool ImportHighlightEnabled
        {
            get { EnsureLoaded(); return s_importEnabled; }
            set { EnsureLoaded(); s_importEnabled = value; EditorPrefs.SetBool(KeyImportEnabled, value); }
        }

        internal static Color ImportHighlightColor
        {
            get { EnsureLoaded(); return s_importColor; }
            set
            {
                EnsureLoaded();
                s_importColor = value;
                EditorPrefs.SetString(KeyImportColor, ColorUtility.ToHtmlStringRGBA(value));
            }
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
            set
            {
                EnsureLoaded();
                s_editorOnlyColor = value;
                EditorPrefs.SetString(KeyEditorOnlyColor, ColorUtility.ToHtmlStringRGBA(value));
            }
        }
    }

    internal static class KaihenSettingsProvider
    {
        [SettingsProvider]
        static SettingsProvider Create()
        {
            return new SettingsProvider(KaihenSettings.PreferencesPath, SettingsScope.User)
            {
                label = KaihenSettings.DisplayName,
                guiHandler = _ => DrawGUI(),
                keywords = new HashSet<string>(new[]
                {
                    "Import", "Highlight", "Hierarchy", "EditorOnly", "インポート", "強調", "ヒエラルキー"
                }),
            };
        }

        static void DrawGUI()
        {
            EditorGUIUtility.labelWidth = 160f;

            EditorGUILayout.LabelField("インポート強調（Projectウィンドウ）", EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            var importEnabled = EditorGUILayout.Toggle("有効", KaihenSettings.ImportHighlightEnabled);
            var color = EditorGUILayout.ColorField("強調色", KaihenSettings.ImportHighlightColor);
            if (EditorGUI.EndChangeCheck())
            {
                KaihenSettings.ImportHighlightEnabled = importEnabled;
                KaihenSettings.ImportHighlightColor = color;
                EditorApplication.RepaintProjectWindow();
            }

            EditorGUILayout.LabelField("強調中のアセット", ImportHighlighter.Count + " 件");
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(EditorGUIUtility.labelWidth);
                if (GUILayout.Button("強調をクリア", GUILayout.Width(110f)))
                    ImportHighlighter.Clear();
                if (GUILayout.Button("色を初期値に戻す", GUILayout.Width(130f)))
                {
                    KaihenSettings.ImportHighlightColor = KaihenSettings.DefaultImportColor;
                    EditorApplication.RepaintProjectWindow();
                }
            }
            EditorGUILayout.HelpBox(
                "直近にインポートしたアセットと、それを含むフォルダに色を付けます。" +
                "unitypackage のように続けて入ったものは 1 回分としてまとめます。" +
                "既存ファイルの保存（再インポート）では強調は切り替わりません。",
                MessageType.None);

            EditorGUILayout.Space(12f);

            EditorGUILayout.LabelField("Hierarchy 拡張", EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            var hierarchyEnabled = EditorGUILayout.Toggle("有効", KaihenSettings.HierarchyEnabled);
            var adjustFaceEmo = EditorGUILayout.Toggle(
                new GUIContent("FaceEmo のボタン位置を調整", "FaceEmo の「Emo」ボタンが EO ボタンと重ならないように、FaceEmo 側の位置オフセットを広げます"),
                KaihenSettings.AdjustFaceEmoIcon);
            var eoColor = EditorGUILayout.ColorField(
                new GUIContent("EditorOnly の色", "EditorOnly の行の色（行全体にうっすら付きます）と EO ボタンの色"), KaihenSettings.EditorOnlyColor);
            if (EditorGUI.EndChangeCheck())
            {
                KaihenSettings.HierarchyEnabled = hierarchyEnabled;
                KaihenSettings.AdjustFaceEmoIcon = adjustFaceEmo;
                KaihenSettings.EditorOnlyColor = eoColor;
                HierarchyToggles.AdjustOtherTools();
                EditorApplication.RepaintHierarchyWindow();
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(EditorGUIUtility.labelWidth);
                if (GUILayout.Button("EditorOnly の色を初期値に戻す", GUILayout.Width(200f)))
                {
                    KaihenSettings.EditorOnlyColor = KaihenSettings.DefaultEditorOnlyColor;
                    EditorApplication.RepaintHierarchyWindow();
                }
            }
            EditorGUILayout.HelpBox(
                "各行の右端に「EO」ボタン（EditorOnly ⇔ Untagged）とアクティブのチェックボックスを表示します。\n" +
                "・複数選択中の行を押すと、選択中のものすべてを同じ状態に揃えます\n" +
                "・Alt を押しながらクリックすると、子オブジェクトもまとめて切り替えます\n" +
                "・どちらも Ctrl+Z で元に戻せます",
                MessageType.None);
        }
    }

    internal static class KaihenMenu
    {
        [MenuItem(KaihenSettings.MenuRoot + "設定を開く", priority = 0)]
        static void OpenSettings() => SettingsService.OpenUserPreferences(KaihenSettings.PreferencesPath);

        [MenuItem(KaihenSettings.MenuRoot + "インポート強調をクリア", priority = 20)]
        static void ClearHighlight() => ImportHighlighter.Clear();
    }
}
