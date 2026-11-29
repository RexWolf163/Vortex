using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Vortex.Unity.DataTestsSystem.Models;

namespace Vortex.Unity.DataTestsSystem.Views
{
    /// <summary>
    /// Запись отчёта в текстовый файл: шапка со статистикой и фильтром, затем строки находок через табуляцию
    /// (открывается и как текст, и как таблица). Кодировка UTF-8 с BOM — чтобы кириллица читалась в Excel.
    /// </summary>
    internal static class ReportTextExporter
    {
        /// <summary>Записать отчёт.</summary>
        /// <param name="path">Файл назначения; перезаписывается.</param>
        /// <param name="report">Отчёт — источник шапки.</param>
        /// <param name="statistics">Сводка с учётом подтверждённых отклонений.</param>
        /// <param name="rows">Выгружаемые находки (то, что видно в окне).</param>
        /// <param name="filterDescription">Описание фильтра, по которому отобраны строки.</param>
        /// <param name="isIgnored">Находка — подтверждённое отклонение.</param>
        public static void Write(string path, CheckReport report, CheckStatistics statistics,
            IReadOnlyList<CheckFinding> rows, string filterDescription, Func<CheckFinding, bool> isIgnored)
        {
            var s = statistics;
            var sb = new StringBuilder();
            sb.AppendLine($"Проверка: {report.Title}");
            sb.AppendLine($"Запуск: {report.RunAt:dd.MM.yyyy HH:mm:ss}");
            sb.AppendLine($"Файлов: {report.ScannedFiles} (пропущено: {report.SkippedFiles})");
            sb.AppendLine($"Найдено: {s.Total}; Норма: {s.Ok}; Предупреждения: {s.Warnings}; Ошибки: {s.Errors}; " +
                          $"Подтверждено: {s.Ignored}");
            sb.AppendLine("По категориям (без подтверждённых):");
            foreach (var category in report.Categories)
                sb.AppendLine($"  {category.Title}: {s.ByCategory[category.Id]}");
            sb.AppendLine($"Фильтр: {filterDescription}");
            sb.AppendLine($"Строк: {rows.Count}");
            sb.AppendLine();

            sb.AppendLine("Категория\tФайл\tВладелец\tПоле\tЦель\tПуть цели\tПояснение\tПодтверждено");
            foreach (var finding in rows)
            {
                var location = finding.Location;
                sb.Append(Cell(report.GetCategory(finding.CategoryId).Title)).Append('\t')
                    .Append(Cell(location.AssetPath)).Append('\t')
                    .Append(Cell(location.OwnerLabel)).Append('\t')
                    .Append(Cell(location.PropertyPath)).Append('\t')
                    .Append(Cell(finding.Target)).Append('\t')
                    .Append(Cell(finding.TargetAssetPath)).Append('\t')
                    .Append(Cell(finding.Details)).Append('\t')
                    .Append(isIgnored(finding) ? "да" : string.Empty).AppendLine();
            }

            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
        }

        private static string Cell(string value) =>
            value.Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ');
    }
}
