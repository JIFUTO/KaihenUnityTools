using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace KaihenUnityTools
{
    /// <summary>Edit &gt; Preferences &gt; 改変Unity便利ツール の設定画面。</summary>
    internal static class KaihenSettingsProvider
    {
        const float LabelWidth = 180f;

        [SettingsProvider]
        static SettingsProvider Create()
        {
            return new SettingsProvider(KaihenSettings.PreferencesPath, SettingsScope.User)
            {
                label = KaihenSettings.DisplayName,
                guiHandler = _ => DrawGUI(),
                keywords = new HashSet<string>
                {
                    "Import", "Highlight", "Hierarchy", "EditorOnly", "FaceEmo",
                    "インポート", "強調", "ヒエラルキー",
                },
            };
        }

        static void DrawGUI()
        {
            // labelWidth は全体で共有される値なので、変えたら必ず元に戻す
            float prevLabelWidth = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = LabelWidth;
            try
            {
                DrawImportHighlightSection();
                EditorGUILayout.Space(12f);
                DrawHierarchySection();
            }
            finally
            {
                EditorGUIUtility.labelWidth = prevLabelWidth;
            }
        }

        static void DrawImportHighlightSection()
        {
            EditorGUILayout.LabelField("インポート強調（Project ウィンドウ）", EditorStyles.boldLabel);

            EditorGUI.BeginChangeCheck();
            bool enabled = EditorGUILayout.Toggle("有効", KaihenSettings.ImportHighlightEnabled);
            var color = EditorGUILayout.ColorField("強調色", KaihenSettings.ImportHighlightColor);
            if (EditorGUI.EndChangeCheck())
            {
                KaihenSettings.ImportHighlightEnabled = enabled;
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
                "直近にインポートしたアセットと、それを含むフォルダに色を付けます。\n" +
                "・unitypackage は、入ったものすべて（上書き更新も含む）を 1 回分として強調します\n" +
                "・ドラッグ＆ドロップ等は、それまで無かったものだけを強調します\n" +
                "・既存アセットの保存や再インポートでは、強調は切り替わりません",
                MessageType.None);
        }

        static void DrawHierarchySection()
        {
            EditorGUILayout.LabelField("Hierarchy 拡張", EditorStyles.boldLabel);

            EditorGUI.BeginChangeCheck();
            bool enabled = EditorGUILayout.Toggle("有効", KaihenSettings.HierarchyEnabled);
            bool adjustFaceEmo = EditorGUILayout.Toggle(
                new GUIContent("FaceEmo のボタン位置を調整",
                    "FaceEmo の「Emo」ボタンが EO ボタンと重ならないように、FaceEmo 側の位置オフセットを広げます"),
                KaihenSettings.AdjustFaceEmoIcon);
            var editorOnlyColor = EditorGUILayout.ColorField(
                new GUIContent("EditorOnly の色", "EditorOnly の行（うっすら付きます）と EO ボタンの色"),
                KaihenSettings.EditorOnlyColor);
            if (EditorGUI.EndChangeCheck())
            {
                KaihenSettings.HierarchyEnabled = enabled;
                KaihenSettings.AdjustFaceEmoIcon = adjustFaceEmo;
                KaihenSettings.EditorOnlyColor = editorOnlyColor;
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
}
