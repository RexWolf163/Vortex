#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Vortex.Sdk.BannersSystem.Presets;
using Vortex.Unity.DataTestsSystem.SelfCheck;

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
            if (ActivePaths().Count == 0)
                return new string[0];
            if (!TryGetActive(out var preset, out var error))
            {
                var text = $"[Banners] {error}";
                Debug.LogError(text);
                throw new InvalidOperationException(text);
            }

            var keys = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in preset.Banners)
                if (!string.IsNullOrEmpty(entry.Key) && seen.Add(entry.Key))
                    keys.Add(entry.Key);
            return keys;
        }

        /// <summary>
        /// Единственный действующий пресет в редакторе. Пресетов не ровно один (текст — общий,
        /// <see cref="BannerSetPresetErrors.CountError"/>) или ассет не загрузился — <c>false</c> с причиной;
        /// реагирует вызывающий.
        /// </summary>
        /// <param name="preset">Действующий пресет; при <c>false</c> — <c>null</c>.</param>
        /// <param name="error">Причина отказа без префикса пакета; при <c>true</c> — <c>null</c>.</param>
        internal static bool TryGetActive(out BannerSetPreset preset, out string error)
        {
            preset = null;
            var paths = ActivePaths();
            error = BannerSetPresetErrors.CountError(paths);
            if (error != null)
                return false;

            preset = AssetDatabase.LoadAssetAtPath<BannerSetPreset>(paths[0]);
            if (preset != null)
                return true;

            error = $"ассет «{paths[0]}» не загрузился.";
            return false;
        }

        /// <summary>
        /// Самопроверка поля ключа баннера по пресету — общая для вьюшки и хэндлера: пресета нет — «проверить не по
        /// чему»; ключа нет среди ключей пресета — ошибка. Два пресета и больше — fast-fail (<see cref="Keys"/>).
        /// </summary>
        /// <param name="key">Значение поля.</param>
        /// <param name="field">Имя поля для строки самопроверки.</param>
        internal static IReadOnlyList<SelfCheckIssue> CheckKey(string key, string field)
        {
            var issues = new List<SelfCheckIssue>();
            if (ActivePaths().Count == 0)
            {
                issues.Add(new SelfCheckIssue(field, SelfCheckIssueKind.NoContext,
                    "пресет баннеров не найден — ключ проверить не по чему."));
                return issues;
            }

            foreach (var presetKey in Keys())
                if (string.Equals(presetKey, key, StringComparison.Ordinal))
                    return issues;

            issues.Add(new SelfCheckIssue(field, SelfCheckIssueKind.Error, $"ключа «{key}» нет в пресете баннеров."));
            return issues;
        }

        // Внутри Resources и не внутри папки Editor на любой глубине (предикат папки — как у SdkSettings).
        private static bool IsActive(string path) =>
            path.Contains("/Resources/") && !(path.StartsWith("Editor/") || path.Contains("/Editor/"));
    }
}
#endif
