#if UNITY_EDITOR && USING_VORTEX_RESOURCE_SYNC
using System.Collections.Generic;
using UnityEditor;
using Vortex.Unity.ResourceSyncSystem.Controllers;
using Vortex.Unity.ResourceSyncSystem.Presets;

namespace Vortex.Unity.ResourceSyncSystem.Editor
{
    /// <summary>
    /// Пути действующих ассетов настроек в редакторе: внутри <c>Resources</c> и вне папок <c>Editor</c> — то
    /// множество, которое попадёт в сборку. Ассеты в Editor-папках (варианты AssetSwap) не учитываются.
    /// </summary>
    /// <remarks>
    /// Кэш на 1 с: поиск ассетов на каждое событие инспектора дорог, настройки меняются редко. Тот же отбор пути
    /// и поиск единственного ассета (<see cref="TryGetActive"/>) — для загрузчика пакета в редакторе, меню и
    /// отрисовщика ключей.
    /// </remarks>
    internal static class ResourceSyncSettingsFinder
    {
        private const double CacheTtlSeconds = 1.0;

        private static string[] _paths;
        private static double _pathsTime;

        /// <summary>Пути действующих ассетов настроек (кэш на 1 с).</summary>
        internal static IReadOnlyList<string> ActivePaths()
        {
            var now = EditorApplication.timeSinceStartup;
            if (_paths != null && now - _pathsTime <= CacheTtlSeconds)
                return _paths;

            var paths = new List<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:" + nameof(ResourceSyncSettings)))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (IsActive(path))
                    paths.Add(path);
            }

            _paths = paths.ToArray();
            _pathsTime = now;
            return _paths;
        }

        /// <summary>
        /// Единственный действующий ассет настроек в редакторе. Ассетов не ровно один (текст — общий,
        /// <see cref="ResourceSyncSettingsController.CountError"/>) или ассет не загрузился — <c>false</c> с причиной;
        /// реагирует вызывающий.
        /// </summary>
        /// <param name="settings">Действующий ассет; при <c>false</c> — <c>null</c>.</param>
        /// <param name="error">Причина отказа без префикса пакета; при <c>true</c> — <c>null</c>.</param>
        internal static bool TryGetActive(out ResourceSyncSettings settings, out string error)
        {
            settings = null;
            var paths = ActivePaths();
            error = ResourceSyncSettingsController.CountError(paths);
            if (error != null)
                return false;

            settings = AssetDatabase.LoadAssetAtPath<ResourceSyncSettings>(paths[0]);
            if (settings != null)
                return true;

            error = $"ассет «{paths[0]}» не загрузился.";
            return false;
        }

        // Внутри Resources и не внутри папки Editor на любой глубине (предикат папки — как у SdkSettings).
        private static bool IsActive(string path) =>
            path.Contains("/Resources/") && !(path.StartsWith("Editor/") || path.Contains("/Editor/"));
    }
}
#endif
