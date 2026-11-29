using System;
using System.Collections.Generic;

namespace Vortex.Unity.DataTestsSystem.Models
{
    /// <summary>
    /// Результат одного прогона одной проверки: объявленные категории, все находки (включая «норму»),
    /// статистика и объём просмотренных файлов.
    /// </summary>
    /// <remarks>
    /// Самовалидация: Id категорий уникальны, каждая находка ссылается на объявленную категорию.
    /// </remarks>
    public sealed class CheckReport
    {
        /// <summary>Id проверки (<see cref="Abstractions.IDataCheck.Id"/>).</summary>
        public string CheckId { get; }

        /// <summary>Название проверки.</summary>
        public string Title { get; }

        /// <summary>Момент завершения прогона (локальное время).</summary>
        public DateTime RunAt { get; }

        /// <summary>Категории в порядке объявления проверкой.</summary>
        public IReadOnlyList<FindingCategory> Categories { get; }

        /// <summary>Все находки прогона.</summary>
        public IReadOnlyList<CheckFinding> Findings { get; }

        /// <summary>Сводка по находкам без учёта подтверждённых отклонений.</summary>
        public CheckStatistics Statistics { get; }

        /// <summary>Сколько файлов просмотрено.</summary>
        public int ScannedFiles { get; }

        /// <summary>Сколько файлов пропущено как вне модели проверки (например, бинарная сериализация).</summary>
        public int SkippedFiles { get; }

        private readonly Dictionary<string, FindingCategory> _categoriesById;

        public CheckReport(string checkId, string title, DateTime runAt, IReadOnlyList<FindingCategory> categories,
            IReadOnlyList<CheckFinding> findings, int scannedFiles, int skippedFiles)
        {
            if (string.IsNullOrEmpty(checkId))
                throw new ArgumentException("Id проверки не задан.", nameof(checkId));
            if (categories == null)
                throw new ArgumentNullException(nameof(categories));
            if (findings == null)
                throw new ArgumentNullException(nameof(findings));

            _categoriesById = new Dictionary<string, FindingCategory>();
            foreach (var category in categories)
            {
                if (category == null)
                    throw new ArgumentException($"[{checkId}] Пустая категория в списке.", nameof(categories));
                if (!_categoriesById.TryAdd(category.Id, category))
                    throw new ArgumentException($"[{checkId}] Категория «{category.Id}» объявлена дважды.",
                        nameof(categories));
            }

            foreach (var finding in findings)
            {
                if (finding == null)
                    throw new ArgumentException($"[{checkId}] Пустая находка в списке.", nameof(findings));
                if (!_categoriesById.ContainsKey(finding.CategoryId))
                    throw new ArgumentException(
                        $"[{checkId}] Находка ссылается на необъявленную категорию «{finding.CategoryId}».",
                        nameof(findings));
            }

            CheckId = checkId;
            Title = string.IsNullOrEmpty(title) ? checkId : title;
            RunAt = runAt;
            Categories = new List<FindingCategory>(categories);
            Findings = new List<CheckFinding>(findings);
            Statistics = new CheckStatistics(_categoriesById, Findings, null);
            ScannedFiles = scannedFiles;
            SkippedFiles = skippedFiles;
        }

        /// <summary>Сводка с учётом подтверждённых отклонений.</summary>
        /// <param name="isIgnored">Находка — подтверждённое отклонение.</param>
        public CheckStatistics ComputeStatistics(Func<CheckFinding, bool> isIgnored) =>
            new(_categoriesById, Findings, isIgnored);

        /// <summary>Категория по Id; null, если такой в отчёте нет.</summary>
        public FindingCategory GetCategory(string id) =>
            id != null && _categoriesById.TryGetValue(id, out var category) ? category : null;
    }
}
