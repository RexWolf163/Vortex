using System;
using System.Collections.Generic;

namespace Vortex.Unity.DataTestsSystem.Models
{
    /// <summary>
    /// Сводка отчёта: сколько найдено, сколько в норме, сколько предупреждений и ошибок, сколько подтверждённых
    /// отклонений и счётчик по каждой категории. Подтверждённое отклонение считается только в <see cref="Ignored"/>:
    /// ни в тяжесть, ни в счётчик категории оно не входит.
    /// </summary>
    public sealed class CheckStatistics
    {
        /// <summary>Всего проверенных значений, включая подтверждённые отклонения.</summary>
        public int Total { get; }

        /// <summary>Значений с категорией <see cref="FindingSeverity.Ok"/>.</summary>
        public int Ok { get; }

        /// <summary>Значений с категорией <see cref="FindingSeverity.Warning"/>, кроме подтверждённых.</summary>
        public int Warnings { get; }

        /// <summary>Значений с категорией <see cref="FindingSeverity.Error"/>, кроме подтверждённых.</summary>
        public int Errors { get; }

        /// <summary>Подтверждённых отклонений (игнорируемых находок).</summary>
        public int Ignored { get; }

        /// <summary>
        /// Количество находок по Id категории без подтверждённых; есть запись для каждой категории отчёта,
        /// включая нулевые.
        /// </summary>
        public IReadOnlyDictionary<string, int> ByCategory { get; }

        /// <param name="isIgnored">Находка — подтверждённое отклонение; null — таких нет.</param>
        internal CheckStatistics(IReadOnlyDictionary<string, FindingCategory> categories,
            IReadOnlyList<CheckFinding> findings, Func<CheckFinding, bool> isIgnored)
        {
            var byCategory = new Dictionary<string, int>();
            foreach (var id in categories.Keys)
                byCategory[id] = 0;

            int ok = 0, warnings = 0, errors = 0, ignored = 0;
            foreach (var finding in findings)
            {
                var severity = categories[finding.CategoryId].Severity;
                if (severity != FindingSeverity.Ok && isIgnored != null && isIgnored(finding))
                {
                    ignored++;
                    continue;
                }

                byCategory[finding.CategoryId]++;
                switch (severity)
                {
                    case FindingSeverity.Ok: ok++; break;
                    case FindingSeverity.Warning: warnings++; break;
                    case FindingSeverity.Error: errors++; break;
                }
            }

            Total = findings.Count;
            Ok = ok;
            Warnings = warnings;
            Errors = errors;
            Ignored = ignored;
            ByCategory = byCategory;
        }
    }
}
