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

        static GUIStyle s_buttonStyle;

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
            {
                // EditorOnly の行は全体をうっすら色付けする（名前の文字は Unity 標準のまま）
                var tint = KaihenSettings.EditorOnlyColor;
                tint.a *= 0.2f;
                EditorGUI.DrawRect(row, tint);
            }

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
