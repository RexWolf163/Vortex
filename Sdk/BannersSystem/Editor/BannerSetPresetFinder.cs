#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Vortex.Sdk.BannersSystem.Presets;

namespace Vortex.Sdk.BannersSystem.Editor
{
    /// <summary>
    /// Поиск действующего пресета баннеров в редакторе и источник ключей его дефолтного набора. Действующий —
    /// внутри <c>Resources</c> и вне папок <c>Editor</c>: то, что попадёт в сборку (варианты AssetSwap не учитываются).
    /// </summary>
    /// <remarks>Кэш путей на 1 с: поиск ассетов на каждое событие инспектора дорог, пресет меняется редко.</remarks>
    internal static class BannerSetPresetFinder
    {
        private const double CacheTtlSeconds = 1.0;

        private static string[] _paths;
        private static double _pathsTime;

        /// <summary>Пути действующих пресетов (кэш на 1 с).</summary>
        internal static IReadOnlyList<string> ActivePaths()
        {
            var now = EditorApplication.timeSinceStartup;
            if (_paths != null && now - _pathsTime <= CacheTtlSeconds)
                return _paths;

            var paths = new List<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:" + nameof(BannerSetPreset)))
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
        /// Ключи дефолтного набора действующего пресета в порядке пресета, без пустых и повторов. Пресета нет —
        /// пустой список; два и больше — ошибка в лог и исключение.
        /// </summary>
        internal static IReadOnlyList<string> Keys()
        {
            var paths = ActivePaths();
            if (paths.Count == 0)
                return new string[0];
            if (paths.Count > 1)
            {
                var text = $"[Banners] {BannerSetPresetErrors.CountError(paths)}";
                Debug.LogError(text);
                throw new InvalidOperationException(text);
            }

            var preset = AssetDatabase.LoadAssetAtPath<BannerSetPreset>(paths[0]);
            var keys = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in preset.Banners)
                if (!string.IsNullOrEmpty(entry.Key) && seen.Add(entry.Key))
                    keys.Add(entry.Key);
            return keys;
        }

        // Внутри Resources и не внутри папки Editor на любой глубине (предикат папки — как у SdkSettings).
        private static bool IsActive(string path) =>
            path.Contains("/Resources/") && !(path.StartsWith("Editor/") || path.Contains("/Editor/"));
    }
}
#endif
