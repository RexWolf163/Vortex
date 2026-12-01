#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using Vortex.Sdk.ContentTagsSystem.Model;
using Vortex.Sdk.ContentTagsSystem.Settings;

namespace Vortex.Sdk.ContentTagsSystem.Editor
{
    /// <summary>
    /// Пункты меню пакета <c>ContentTagsSystem</c>. Отдельно от <see cref="ContentTagsWindow"/>:
    /// тут быстрый доступ к ассету настроек, там — ревизия разметки.
    /// </summary>
    public static class MenuController
    {
        [MenuItem("Tools/Vortex/Content Tags/Settings")]
        public static void PingSettings()
        {
            // Ассет не ICoreAsset и может лежать в любой папке Resources — ищем по типу, оставляем действующие:
            // внутри Resources и вне папок Editor (варианты AssetSwap не учитываются).
            var paths = ContentTagsCatalog.ActivePaths();
            if (paths.Count == 0)
            {
                Debug.LogError("[ContentTags] Ассет настроек не найден. Создайте его через " +
                               "'Create/Vortex/Settings/Content Tags' и положите в папку Resources.");
                return;
            }

            if (paths.Count > 1)
                Debug.LogWarning($"[ContentTags] В Resources несколько ассетов настроек ({paths.Count}) — " +
                                 $"в сборке берётся первый: {string.Join(", ", paths)}.");

            var settings = AssetDatabase.LoadAssetAtPath<ContentSettings>(paths[0]);
            if (settings == null)
                return;

            Selection.activeObject = settings;
            EditorGUIUtility.PingObject(settings);
        }

        [MenuItem("Tools/Vortex/Configs/ContentTags Settings")]
        public static void PingSettingsAlt() => PingSettings();
    }
}
#endif
