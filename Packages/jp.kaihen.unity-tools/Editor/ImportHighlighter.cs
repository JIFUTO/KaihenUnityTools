using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace KaihenUnityTools
{
    /// <summary>
    /// 直近にインポートしたアセットを Project ウィンドウで強調表示する。
    ///
    /// 「インポートしたもの」の判定:
    /// ・unitypackage のインポート中（importPackageStarted 〜 Completed）に入ったものはすべて（上書き更新も含む）
    /// ・それ以外（エクスプローラーからのドラッグ＆ドロップ等）は、それまでプロジェクトに無かったパスだけ
    /// これにより、既存アセットの保存・再インポート・他ツールの自動保存では強調が切り替わらない。
    ///
    /// ・パスは HashSet で完全一致判定（前方一致で別フォルダに誤爆しない）
    /// ・新しいアセットを含むフォルダも薄く強調
    /// ・状態は SessionState に保存するので、スクリプト再コンパイル（ドメインリロード）を挟んでも消えない
    /// </summary>
    [InitializeOnLoad]
    internal static class ImportHighlighter
    {
        const string SessionKeyPaths = "KaihenUnityTools.ImportHighlight.Paths";
        const string SessionKeyLastTime = "KaihenUnityTools.ImportHighlight.LastTime";
        const string SessionKeyPackageStart = "KaihenUnityTools.ImportHighlight.PackageImportStartedAt";
        const string SessionKeyPackagePendingReset = "KaihenUnityTools.ImportHighlight.PackagePendingReset";

        // パッケージ以外で、この秒数以内に続いた追加は同じ 1 回分としてまとめる
        const double MergeWindowSeconds = 30.0;

        // 開始イベントだけ来て完了イベントが来なかった場合の保険
        const double PackageImportTimeoutSeconds = 30.0 * 60.0;

        static readonly HashSet<string> s_assets = new HashSet<string>(StringComparer.Ordinal);
        static readonly HashSet<string> s_folders = new HashSet<string>(StringComparer.Ordinal);

        // プロジェクトに既にあるパス（新規判定用）。ドメインリロードごとに作り直す（数万件で数十 ms）
        static readonly HashSet<string> s_known = new HashSet<string>(StringComparer.Ordinal);

        static ImportHighlighter()
        {
            Load();
            foreach (var p in AssetDatabase.GetAllAssetPaths())
                s_known.Add(p);

            EditorApplication.projectWindowItemOnGUI -= OnProjectWindowItemGUI;
            EditorApplication.projectWindowItemOnGUI += OnProjectWindowItemGUI;

            AssetDatabase.importPackageStarted -= OnPackageImportStarted;
            AssetDatabase.importPackageStarted += OnPackageImportStarted;
            AssetDatabase.importPackageCompleted -= OnPackageImportEnded;
            AssetDatabase.importPackageCompleted += OnPackageImportEnded;
            AssetDatabase.importPackageCancelled -= OnPackageImportEnded;
            AssetDatabase.importPackageCancelled += OnPackageImportEnded;
            AssetDatabase.importPackageFailed -= OnPackageImportFailed;
            AssetDatabase.importPackageFailed += OnPackageImportFailed;
        }

        internal static int Count => s_assets.Count;

        internal static void Clear()
        {
            s_assets.Clear();
            s_folders.Clear();
            Save();
            EditorApplication.RepaintProjectWindow();
        }

        static bool IsImportingPackage
        {
            get
            {
                double started = SessionState.GetFloat(SessionKeyPackageStart, -1f);
                if (started < 0f) return false;
                double now = EditorApplication.timeSinceStartup;
                return now >= started && now - started < PackageImportTimeoutSeconds;
            }
        }

        static void OnPackageImportStarted(string packageName)
        {
            // 新しいパッケージのインポート = 新しい 1 回分。
            // 実際にアセットが入ってきた時点で前回分を消す（中身が同じで何も入らなければ前回分を残す）
            SessionState.SetFloat(SessionKeyPackageStart, (float)EditorApplication.timeSinceStartup);
            SessionState.SetBool(SessionKeyPackagePendingReset, true);
        }

        static void OnPackageImportEnded(string packageName)
        {
            SessionState.EraseFloat(SessionKeyPackageStart);
            SessionState.EraseBool(SessionKeyPackagePendingReset);
            // パッケージ直後に続く追加（インポート後処理など）もまとめられるように時刻を更新
            SessionState.SetFloat(SessionKeyLastTime, (float)EditorApplication.timeSinceStartup);
            EditorApplication.RepaintProjectWindow();
        }

        static void OnPackageImportFailed(string packageName, string errorMessage) => OnPackageImportEnded(packageName);

        internal static void OnAssetsChanged(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            bool changed = false;

            // 削除・移動に追従
            foreach (var p in deleted)
            {
                s_known.Remove(p);
                changed |= s_assets.Remove(p);
            }
            for (int i = 0; i < moved.Length && i < movedFrom.Length; i++)
            {
                s_known.Remove(movedFrom[i]);
                s_known.Add(moved[i]);
                if (s_assets.Remove(movedFrom[i]))
                {
                    AddWithParents(moved[i]);
                    changed = true;
                }
            }

            bool importingPackage = IsImportingPackage;
            List<string> targets = null;
            foreach (var p in imported)
            {
                bool isNew = s_known.Add(p);
                if (!IsProjectPath(p)) continue;
                if (importingPackage || isNew)
                    (targets ??= new List<string>()).Add(p);
            }

            if (targets != null)
            {
                double t = EditorApplication.timeSinceStartup;
                if (importingPackage)
                {
                    if (SessionState.GetBool(SessionKeyPackagePendingReset, false))
                    {
                        SessionState.SetBool(SessionKeyPackagePendingReset, false);
                        s_assets.Clear();
                        s_folders.Clear();
                    }
                }
                else
                {
                    double last = SessionState.GetFloat(SessionKeyLastTime, -1f);
                    if (last < 0f || t < last || t - last > MergeWindowSeconds)
                    {
                        s_assets.Clear();
                        s_folders.Clear();
                    }
                }
                foreach (var p in targets)
                    AddWithParents(p);
                SessionState.SetFloat(SessionKeyLastTime, (float)t);
                changed = true;
            }

            if (changed)
            {
                Save();
                EditorApplication.RepaintProjectWindow();
            }
        }

        static bool IsProjectPath(string p) =>
            p.StartsWith("Assets/", StringComparison.Ordinal) || p.StartsWith("Packages/", StringComparison.Ordinal);

        static void AddWithParents(string assetPath)
        {
            s_assets.Add(assetPath);
            int slash = assetPath.LastIndexOf('/');
            while (slash > 0)
            {
                var parent = assetPath.Substring(0, slash);
                if (!s_folders.Add(parent)) break; // それより上は登録済み
                slash = parent.LastIndexOf('/');
            }
        }

        static void Save()
        {
            SessionState.SetString(SessionKeyPaths, string.Join("\n", s_assets));
        }

        static void Load()
        {
            s_assets.Clear();
            s_folders.Clear();
            var saved = SessionState.GetString(SessionKeyPaths, string.Empty);
            if (string.IsNullOrEmpty(saved)) return;
            foreach (var p in saved.Split('\n'))
                if (p.Length > 0) AddWithParents(p);
        }

        static void OnProjectWindowItemGUI(string guid, Rect rect)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (s_assets.Count == 0 || !KaihenSettings.ImportHighlightEnabled) return;

            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(path)) return;

            var color = KaihenSettings.ImportHighlightColor;
            if (s_assets.Contains(path))
            {
                EditorGUI.DrawRect(rect, color);
            }
            else if (s_folders.Contains(path))
            {
                color.a *= 0.45f;
                EditorGUI.DrawRect(rect, color);
            }
        }
    }

    internal sealed class ImportHighlightPostprocessor : AssetPostprocessor
    {
        static void OnPostprocessAllAssets(string[] importedAssets, string[] deletedAssets,
            string[] movedAssets, string[] movedFromAssetPaths)
        {
            ImportHighlighter.OnAssetsChanged(importedAssets, deletedAssets, movedAssets, movedFromAssetPaths);
        }
    }
}
