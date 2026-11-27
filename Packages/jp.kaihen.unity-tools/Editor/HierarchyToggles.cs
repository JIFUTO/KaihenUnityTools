using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace KaihenUnityTools
{
    /// <summary>
    /// Hierarchy の各行に「EO」ボタン（EditorOnly ⇔ Untagged）とアクティブのチェックボックスを追加する。
    /// ・複数選択中の行を押すと選択中すべてを同じ状態に揃える
    /// ・Alt+クリックで子オブジェクトも含めて切り替える
    /// ・すべて Undo 可能
    /// 描画中は GameObject の参照とタグ比較だけで、重い検索はしない。
    /// </summary>
    [InitializeOnLoad]
    internal static class HierarchyToggles
    {
        const string EditorOnlyTag = "EditorOnly";
        const string UntaggedTag = "Untagged";

        const float ToggleWidth = 16f;
        const float ButtonWidth = 30f;
        const float Spacing = 3f;

        /// <summary>このツールが行の右端に使う幅。他ツールのアイコン位置の調整に使う。</summary>
        internal const float UsedWidth = ToggleWidth + Spacing + ButtonWidth;

        // FaceEmo の「Emo」ボタンは行の右端から、この EditorPrefs の値だけ左に描かれる（FaceEmo 側の設定）
        const string FaceEmoOffsetKey = "FaceEmo_HierarchyIconOffset";
        const float FaceEmoDefaultOffset = 20f;
        const float FaceEmoGap = 4f;

        static readonly GUIContent s_activeContent = new GUIContent(string.Empty,
            "アクティブの ON/OFF\n複数選択中ならまとめて、Alt+クリックで子も含めて切り替え");
        static readonly GUIContent s_editorOnlyContent = new GUIContent("EO",
            "EditorOnly タグの切り替え（外すと Untagged）\n複数選択中ならまとめて、Alt+クリックで子も含めて切り替え");

        const float IconSize = 16f;
        const float LabelOffset = 18f; // Hierarchy のアイコン幅 + 余白（Unity 標準の名前の描画位置）

        // Hierarchy の背景色（Unity 標準の名前を塗りつぶして描き直すために使う）
        static readonly Color DarkSkinRowBackground = new Color(0.2196f, 0.2196f, 0.2196f, 1f);
        static readonly Color LightSkinRowBackground = new Color(0.7843f, 0.7843f, 0.7843f, 1f);
        static readonly Color DarkSkinRowHoverBackground = new Color(0.2667f, 0.2667f, 0.2667f, 1f);

        static GUIStyle s_buttonStyle;
        static GUIStyle s_editorOnlyLabelStyle;
        static readonly GUIContent s_nameContent = new GUIContent();

        static HierarchyToggles()
        {
            EditorApplication.hierarchyWindowItemOnGUI -= OnHierarchyItemGUI;
            EditorApplication.hierarchyWindowItemOnGUI += OnHierarchyItemGUI;
            AdjustOtherTools();
        }

        /// <summary>
        /// 他ツールのアイコンと重ならないように調整する。
        /// FaceEmo: Emo ボタンの位置オフセット（FaceEmo の設定画面にもある値）を、このツールの幅より小さいときだけ広げる。
        /// </summary>
        internal static void AdjustOtherTools()
        {
            if (!KaihenSettings.HierarchyEnabled || !KaihenSettings.AdjustFaceEmoIcon) return;
            float required = UsedWidth + FaceEmoGap;
            float current = EditorPrefs.GetFloat(FaceEmoOffsetKey, FaceEmoDefaultOffset);
            if (current < required)
            {
                EditorPrefs.SetFloat(FaceEmoOffsetKey, required);
                EditorApplication.RepaintHierarchyWindow();
            }
        }

        static void OnHierarchyItemGUI(int instanceId, Rect row)
        {
            if (!KaihenSettings.HierarchyEnabled) return;
            var go = EditorUtility.InstanceIDToObject(instanceId) as GameObject;
            if (go == null) return; // シーンのヘッダー行など

            var evt = Event.current;
            bool isEditorOnly = go.CompareTag(EditorOnlyTag);

            if (isEditorOnly && evt.type == EventType.Repaint)
                DrawEditorOnlyRow(instanceId, go, row);

            var toggleRect = new Rect(row.xMax - ToggleWidth, row.y, ToggleWidth, row.height);
            var buttonRect = new Rect(toggleRect.x - Spacing - ButtonWidth, row.y, ButtonWidth, row.height);

            // アクティブ
            EditorGUI.BeginChangeCheck();
            bool active = GUI.Toggle(toggleRect, go.activeSelf, s_activeContent);
            if (EditorGUI.EndChangeCheck())
                SetActive(go, active, evt.alt);

            // EditorOnly
            if (s_buttonStyle == null)
            {
                s_buttonStyle = new GUIStyle(EditorStyles.miniButton)
                {
                    fontSize = 11,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    padding = new RectOffset(0, 0, 0, 0),
                    margin = new RectOffset(0, 0, 0, 0),
                    fixedHeight = 0f,
                };
            }
            var prevBg = GUI.backgroundColor;
            var prevColor = GUI.color;
            if (isEditorOnly) GUI.backgroundColor = KaihenSettings.EditorOnlyColor * 1.6f;
            else GUI.color = new Color(prevColor.r, prevColor.g, prevColor.b, prevColor.a * 0.55f);
            bool clicked = GUI.Button(buttonRect, s_editorOnlyContent, s_buttonStyle);
            GUI.backgroundColor = prevBg;
            GUI.color = prevColor;
            if (clicked)
                SetEditorOnly(go, !isEditorOnly, evt.alt);
        }

        /// <summary>
        /// EditorOnly の行: 行全体を薄い色で塗り、名前を白で描き直す。
        /// Unity 標準の名前（青や灰色の文字）が透けないよう、名前の部分は背景色で塗ってから薄い色を重ねる。
        /// 選択中の行は Unity の選択表示をそのまま見せる。非アクティブは白を薄くして区別を残す。
        /// </summary>
        static void DrawEditorOnlyRow(int instanceId, GameObject go, Rect row)
        {
            var tint = KaihenSettings.EditorOnlyColor;
            tint.a *= 0.2f;

            bool redrawName = EditorGUIUtility.isProSkin && !Selection.Contains(instanceId);
            if (!redrawName)
            {
                EditorGUI.DrawRect(row, tint);
                return;
            }

            if (s_editorOnlyLabelStyle == null)
            {
                s_editorOnlyLabelStyle = new GUIStyle(EditorStyles.label)
                {
                    padding = new RectOffset(0, 0, 0, 0),
                    margin = new RectOffset(0, 0, 0, 0),
                    alignment = TextAnchor.MiddleLeft,
                    clipping = TextClipping.Clip,
                };
            }

            bool active = go.activeInHierarchy;
            var textColor = active ? Color.white : new Color(1f, 1f, 1f, 0.55f);
            s_editorOnlyLabelStyle.normal.textColor = textColor;
            s_editorOnlyLabelStyle.hover.textColor = textColor;

            s_nameContent.text = go.name;
            float textWidth = s_editorOnlyLabelStyle.CalcSize(s_nameContent).x;
            float maxWidth = row.width - UsedWidth - Spacing;
            float nameWidth = Mathf.Min(LabelOffset + textWidth + 6f, maxWidth);

            // 名前の部分を背景色で塗りつぶす → 行全体に薄い色 → アイコンと白い名前
            if (nameWidth > 0f)
                EditorGUI.DrawRect(new Rect(row.x, row.y, nameWidth, row.height),
                    IsHovered(row) ? DarkSkinRowHoverBackground : DarkSkinRowBackground);
            EditorGUI.DrawRect(row, tint);
            if (nameWidth <= LabelOffset) return;

            var icon = PrefabUtility.GetIconForGameObject(go);
            if (icon != null)
            {
                var prev = GUI.color;
                if (!active) GUI.color = new Color(prev.r, prev.g, prev.b, prev.a * 0.55f);
                GUI.DrawTexture(new Rect(row.x, row.y + (row.height - IconSize) * 0.5f, IconSize, IconSize), icon, ScaleMode.ScaleToFit);
                GUI.color = prev;
            }

            var labelRect = new Rect(row.x + LabelOffset, row.y, nameWidth - LabelOffset, row.height);
            s_editorOnlyLabelStyle.Draw(labelRect, s_nameContent, false, false, false, false);
        }

        /// <summary>マウスが Hierarchy のこの行の上にあるか（Unity はその行の背景を少し明るくする）</summary>
        static bool IsHovered(Rect row)
        {
            var over = EditorWindow.mouseOverWindow;
            if (over == null || over.GetType().Name != "SceneHierarchyWindow") return false;
            var mouse = Event.current.mousePosition;
            return mouse.y >= row.yMin && mouse.y < row.yMax;
        }

        static GameObject[] CollectTargets(GameObject clicked, bool includeChildren)
        {
            var targets = new List<GameObject>();
            var selected = Selection.gameObjects;
            if (selected.Length > 1 && Array.IndexOf(selected, clicked) >= 0)
            {
                foreach (var g in selected)
                    if (g != null && g.scene.IsValid()) targets.Add(g); // シーン上のものだけ
            }
            else
            {
                targets.Add(clicked);
            }

            if (includeChildren)
            {
                var seen = new HashSet<GameObject>(targets);
                int count = targets.Count;
                for (int i = 0; i < count; i++)
                {
                    foreach (var t in targets[i].GetComponentsInChildren<Transform>(true))
                        if (seen.Add(t.gameObject)) targets.Add(t.gameObject);
                }
            }
            return targets.ToArray();
        }

        static void SetActive(GameObject clicked, bool active, bool includeChildren)
        {
            var targets = CollectTargets(clicked, includeChildren);
            Undo.IncrementCurrentGroup();
            Undo.RecordObjects(targets, active ? "アクティブを ON" : "アクティブを OFF");
            foreach (var g in targets)
                if (g.activeSelf != active) g.SetActive(active);
        }

        static void SetEditorOnly(GameObject clicked, bool editorOnly, bool includeChildren)
        {
            var targets = CollectTargets(clicked, includeChildren);
            var tag = editorOnly ? EditorOnlyTag : UntaggedTag;
            Undo.IncrementCurrentGroup();
            Undo.RecordObjects(targets, editorOnly ? "EditorOnly を設定" : "EditorOnly を解除");
            foreach (var g in targets)
                if (!g.CompareTag(tag)) g.tag = tag;
            EditorApplication.RepaintHierarchyWindow();
        }
    }
}
