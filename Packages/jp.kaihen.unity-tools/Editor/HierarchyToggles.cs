using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace KaihenUnityTools
{
    /// <summary>
    /// Hierarchy の各行の右端に「EO」ボタン（EditorOnly ⇔ Untagged）とアクティブのチェックボックスを追加する。
    /// ・複数選択中の行を押すと、選択中すべてを同じ状態に揃える
    /// ・Alt+クリックで子オブジェクトも含めて切り替える
    /// ・すべて Undo 可能（Undo を記録するので、NDMF などのプレビューもその場で更新される）
    /// 描画のたびに呼ばれるので、ここでは GameObject の参照とタグ比較程度の軽い処理だけを行う。
    /// </summary>
    [InitializeOnLoad]
    internal static class HierarchyToggles
    {
        const string EditorOnlyTag = "EditorOnly";
        const string UntaggedTag = "Untagged";

        // レイアウト
        const float ToggleWidth = 16f;
        const float ButtonWidth = 30f;
        const float Spacing = 3f;
        const float IconSize = 16f;
        const float LabelOffset = 18f; // アイコン幅 + 余白（Unity 標準の名前の描画位置）
        const float NamePadding = 6f;

        /// <summary>このツールが行の右端に使う幅。</summary>
        internal const float UsedWidth = ToggleWidth + Spacing + ButtonWidth;

        // EditorOnly の行の表示
        const float RowTintAlpha = 0.2f;
        const float InactiveAlpha = 0.55f;
        const float ButtonColorBoost = 1.6f;

        // ダークテーマの Hierarchy の背景色（通常 / マウスを乗せた行）。
        // 名前を白で描き直すとき、下にある Unity 標準の名前を隠すために使う。
        static readonly Color RowBackground = new Color(0.2196f, 0.2196f, 0.2196f, 1f);
        static readonly Color RowHoverBackground = new Color(0.2667f, 0.2667f, 0.2667f, 1f);

        // FaceEmo の「Emo」ボタンは、行の右端からこの EditorPrefs の値（px）だけ左に描かれる（FaceEmo 側の設定）
        const string FaceEmoOffsetKey = "FaceEmo_HierarchyIconOffset";
        const float FaceEmoDefaultOffset = 20f;
        const float FaceEmoGap = 4f;

        static readonly GUIContent s_activeContent = new GUIContent(string.Empty,
            "アクティブの ON/OFF\n複数選択中ならまとめて、Alt+クリックで子も含めて切り替え");
        static readonly GUIContent s_editorOnlyContent = new GUIContent("EO",
            "EditorOnly タグの切り替え（外すと Untagged）\n複数選択中ならまとめて、Alt+クリックで子も含めて切り替え");
        static readonly GUIContent s_nameContent = new GUIContent();

        static GUIStyle s_buttonStyle;
        static GUIStyle s_nameStyle;

        static HierarchyToggles()
        {
            EditorApplication.hierarchyWindowItemOnGUI -= OnHierarchyItemGUI;
            EditorApplication.hierarchyWindowItemOnGUI += OnHierarchyItemGUI;
            AdjustOtherTools();
        }

        /// <summary>
        /// 他ツールのボタンと重ならないように調整する。
        /// FaceEmo: Emo ボタンの位置オフセット（FaceEmo の設定画面にもある値）が足りないときだけ広げる。
        /// </summary>
        internal static void AdjustOtherTools()
        {
            if (!KaihenSettings.HierarchyEnabled || !KaihenSettings.AdjustFaceEmoIcon) return;

            float required = UsedWidth + FaceEmoGap;
            if (EditorPrefs.GetFloat(FaceEmoOffsetKey, FaceEmoDefaultOffset) >= required) return;

            EditorPrefs.SetFloat(FaceEmoOffsetKey, required);
            EditorApplication.RepaintHierarchyWindow();
        }

        static void OnHierarchyItemGUI(int instanceId, Rect row)
        {
            if (!KaihenSettings.HierarchyEnabled) return;
            if (!(EditorUtility.InstanceIDToObject(instanceId) is GameObject go)) return; // シーンのヘッダー行など

            var evt = Event.current;
            bool isEditorOnly = go.CompareTag(EditorOnlyTag);

            if (isEditorOnly && evt.type == EventType.Repaint)
                DrawEditorOnlyRow(instanceId, go, row);

            var toggleRect = new Rect(row.xMax - ToggleWidth, row.y, ToggleWidth, row.height);
            var buttonRect = new Rect(toggleRect.x - Spacing - ButtonWidth, row.y, ButtonWidth, row.height);

            EditorGUI.BeginChangeCheck();
            bool active = GUI.Toggle(toggleRect, go.activeSelf, s_activeContent);
            if (EditorGUI.EndChangeCheck())
                SetActive(go, active, evt.alt);

            if (DrawEditorOnlyButton(buttonRect, isEditorOnly))
                SetEditorOnly(go, !isEditorOnly, evt.alt);
        }

        static bool DrawEditorOnlyButton(Rect rect, bool isEditorOnly)
        {
            s_buttonStyle ??= new GUIStyle(EditorStyles.miniButton)
            {
                fontSize = 11,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0),
                fixedHeight = 0f,
            };

            var prevBackground = GUI.backgroundColor;
            var prevColor = GUI.color;
            if (isEditorOnly)
            {
                var c = KaihenSettings.EditorOnlyColor;
                GUI.backgroundColor = new Color(c.r * ButtonColorBoost, c.g * ButtonColorBoost, c.b * ButtonColorBoost, 1f);
            }
            else
            {
                GUI.color = new Color(prevColor.r, prevColor.g, prevColor.b, prevColor.a * InactiveAlpha);
            }

            bool clicked = GUI.Button(rect, s_editorOnlyContent, s_buttonStyle);

            GUI.backgroundColor = prevBackground;
            GUI.color = prevColor;
            return clicked;
        }

        /// <summary>
        /// EditorOnly の行: 行全体を薄い色で塗り、名前を白で描き直す。
        /// ・下にある Unity 標準の名前が透けないよう、名前の部分は背景色で塗ってから薄い色を重ねる
        /// ・選択中の行は Unity の選択表示を、ライトテーマでは標準の文字色をそのまま見せる（薄い色だけ付ける）
        /// ・非アクティブは白を薄くして区別を残す
        /// </summary>
        static void DrawEditorOnlyRow(int instanceId, GameObject go, Rect row)
        {
            var tint = KaihenSettings.EditorOnlyColor;
            tint.a *= RowTintAlpha;

            if (!EditorGUIUtility.isProSkin || Selection.Contains(instanceId))
            {
                EditorGUI.DrawRect(row, tint);
                return;
            }

            s_nameStyle ??= new GUIStyle(EditorStyles.label)
            {
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0),
                alignment = TextAnchor.MiddleLeft,
                clipping = TextClipping.Clip,
            };

            bool active = go.activeInHierarchy;
            var textColor = new Color(1f, 1f, 1f, active ? 1f : InactiveAlpha);
            s_nameStyle.normal.textColor = textColor;
            s_nameStyle.hover.textColor = textColor;

            s_nameContent.text = go.name;
            float nameWidth = Mathf.Min(
                LabelOffset + s_nameStyle.CalcSize(s_nameContent).x + NamePadding,
                row.width - UsedWidth - Spacing);

            if (nameWidth > 0f)
                EditorGUI.DrawRect(new Rect(row.x, row.y, nameWidth, row.height),
                    IsMouseOverRow(row) ? RowHoverBackground : RowBackground);
            EditorGUI.DrawRect(row, tint);
            if (nameWidth <= LabelOffset) return;

            var icon = PrefabUtility.GetIconForGameObject(go);
            if (icon != null)
            {
                var prevColor = GUI.color;
                if (!active) GUI.color = new Color(prevColor.r, prevColor.g, prevColor.b, prevColor.a * InactiveAlpha);
                var iconRect = new Rect(row.x, row.y + (row.height - IconSize) * 0.5f, IconSize, IconSize);
                GUI.DrawTexture(iconRect, icon, ScaleMode.ScaleToFit);
                GUI.color = prevColor;
            }

            var labelRect = new Rect(row.x + LabelOffset, row.y, nameWidth - LabelOffset, row.height);
            s_nameStyle.Draw(labelRect, s_nameContent, false, false, false, false);
        }

        /// <summary>
        /// マウスが Hierarchy のこの行の上にあるか（Unity はその行の背景を少し明るくする）。
        /// SceneHierarchyWindow は internal 型なので名前で判定する。
        /// </summary>
        static bool IsMouseOverRow(Rect row)
        {
            var window = EditorWindow.mouseOverWindow;
            if (window == null || window.GetType().Name != "SceneHierarchyWindow") return false;
            float y = Event.current.mousePosition.y;
            return y >= row.yMin && y < row.yMax;
        }

        /// <summary>
        /// 切り替え対象を集める。押した行が複数選択に含まれていれば選択中すべて、そうでなければ押した行だけ。
        /// Alt のときは子孫も含める。シーン上の編集可能なものだけを対象にする。
        /// </summary>
        static GameObject[] CollectTargets(GameObject clicked, bool includeChildren)
        {
            var roots = new List<GameObject>();
            var selected = Selection.gameObjects;
            if (selected.Length > 1 && Array.IndexOf(selected, clicked) >= 0)
                roots.AddRange(selected);
            else
                roots.Add(clicked);

            var targets = new List<GameObject>();
            var seen = new HashSet<GameObject>();
            foreach (var root in roots)
            {
                if (!includeChildren)
                {
                    if (IsEditable(root) && seen.Add(root)) targets.Add(root);
                    continue;
                }
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    if (IsEditable(t.gameObject) && seen.Add(t.gameObject)) targets.Add(t.gameObject);
            }
            return targets.ToArray();
        }

        static bool IsEditable(GameObject go) =>
            go != null && go.scene.IsValid() && (go.hideFlags & HideFlags.NotEditable) == 0;

        static void SetActive(GameObject clicked, bool active, bool includeChildren)
        {
            var targets = CollectTargets(clicked, includeChildren);
            if (targets.Length == 0) return;

            Undo.IncrementCurrentGroup();
            Undo.RecordObjects(targets, active ? "アクティブを ON" : "アクティブを OFF");
            foreach (var go in targets)
                if (go.activeSelf != active) go.SetActive(active);
        }

        static void SetEditorOnly(GameObject clicked, bool editorOnly, bool includeChildren)
        {
            var targets = CollectTargets(clicked, includeChildren);
            if (targets.Length == 0) return;

            var tag = editorOnly ? EditorOnlyTag : UntaggedTag;
            Undo.IncrementCurrentGroup();
            Undo.RecordObjects(targets, editorOnly ? "EditorOnly を設定" : "EditorOnly を解除");
            foreach (var go in targets)
                if (!go.CompareTag(tag)) go.tag = tag;
            EditorApplication.RepaintHierarchyWindow();
        }
    }
}
