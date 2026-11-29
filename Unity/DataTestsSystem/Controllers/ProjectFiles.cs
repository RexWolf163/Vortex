using System;
using System.Collections.Generic;
using System.IO;
using Vortex.Unity.DataTestsSystem.Config;

namespace Vortex.Unity.DataTestsSystem.Controllers
{
    /// <summary>
    /// Сбор файлов проекта для проверок: всё под <c>Assets/</c> с заданными расширениями, кроме папок из
    /// <see cref="DataTestsSettings"/> и того, что Unity сама не импортирует (сегменты пути с «.» в начале
    /// или «~» в конце).
    /// </summary>
    public static class ProjectFiles
    {
        private const string Root = "Assets";

        /// <summary>
        /// Пути файлов (<c>Assets/...</c>, разделитель «/»), отсортированные по возрастанию.
        /// </summary>
        /// <param name="extensions">Расширения с точкой, например <c>.prefab</c>; регистр не важен.</param>
        /// <param name="settings">Настройки исключений; null — без исключений.</param>
        public static List<string> Collect(IReadOnlyCollection<string> extensions, DataTestsSettings settings)
        {
            var wanted = new HashSet<string>(extensions, StringComparer.OrdinalIgnoreCase);
            var excluded = settings != null ? settings.GetExcludedFolderPrefixes() : Array.Empty<string>();

            var result = new List<string>();
            foreach (var file in Directory.EnumerateFiles(Root, "*", SearchOption.AllDirectories))
            {
                if (!wanted.Contains(Path.GetExtension(file)))
                    continue;

                var path = file.Replace('\\', '/');
                if (IsIgnoredByUnity(path) || IsExcluded(path, excluded))
                    continue;

                result.Add(path);
            }

            result.Sort(StringComparer.Ordinal);
            return result;
        }

        /// <summary>Файл лежит в папке, исключённой в <paramref name="settings"/>; null — исключений нет.</summary>
        public static bool IsExcluded(string assetPath, DataTestsSettings settings) =>
            settings != null && IsExcluded(assetPath, settings.GetExcludedFolderPrefixes());

        private static bool IsExcluded(string path, IReadOnlyList<string> excludedPrefixes)
        {
            foreach (var prefix in excludedPrefixes)
                if (path.StartsWith(prefix, StringComparison.Ordinal))
                    return true;
            return false;
        }

        private static bool IsIgnoredByUnity(string path)
        {
            foreach (var segment in path.Split('/'))
                if (segment.StartsWith(".", StringComparison.Ordinal) || segment.EndsWith("~", StringComparison.Ordinal))
                    return true;
            return false;
        }
    }
}
