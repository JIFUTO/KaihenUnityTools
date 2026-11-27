using UnityEditor;

namespace KaihenUnityTools
{
    /// <summary>Tools &gt; 改変Unity便利ツール のメニュー。</summary>
    internal static class KaihenMenu
    {
        [MenuItem(KaihenSettings.MenuRoot + "設定を開く", priority = 0)]
        static void OpenSettings() => SettingsService.OpenUserPreferences(KaihenSettings.PreferencesPath);

        [MenuItem(KaihenSettings.MenuRoot + "インポート強調をクリア", priority = 20)]
        static void ClearImportHighlight() => ImportHighlighter.Clear();
    }
}
