using System.Collections.Generic;
using Vortex.Unity.DataTestsSystem.Models;

namespace Vortex.NaniExtensions.DataTestsLocalization
{
    /// <summary>
    /// Накопитель находок прогона проверки локализации. Цель в окне — короткий текст: длинный обрезается.
    /// </summary>
    internal sealed class LocalizationFindings
    {
        private const int TargetLimit = 200;

        /// <summary>Находки в порядке добавления.</summary>
        public List<CheckFinding> Findings { get; } = new();

        /// <summary>Добавить находку с проблемой.</summary>
        /// <param name="location">Место.</param>
        /// <param name="target">Текст записи (перевод или исходник); может быть null.</param>
        /// <param name="targetAssetPath">Файл исходника для подсветки; может быть null.</param>
        /// <param name="categoryId">Категория из <see cref="LocalizationCategories"/>.</param>
        /// <param name="details">Пояснение.</param>
        public void Add(FindingLocation location, string target, string targetAssetPath, string categoryId,
            string details) =>
            Findings.Add(new CheckFinding(location, Shorten(target), targetAssetPath, categoryId, details));

        /// <summary>Добавить находку «в норме».</summary>
        public void AddOk(FindingLocation location, string target = null, string targetAssetPath = null) =>
            Findings.Add(new CheckFinding(location, Shorten(target), targetAssetPath, LocalizationCategories.Ok));

        private static string Shorten(string text)
        {
            if (string.IsNullOrEmpty(text))
                return text;
            return text.Length <= TargetLimit ? text : text.Substring(0, TargetLimit) + "…";
        }
    }
}
