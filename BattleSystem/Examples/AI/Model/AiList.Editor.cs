#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.AI.Model
{
    /// <summary>
    /// Самопроверка списка ИИ: он не пуст, ключи не повторяются, сумма весов помещается в одну кость, затем замечания
    /// строк. Вызывает владелец списка.
    /// </summary>
    public sealed partial class AiList : ISelfCheck
    {
        /// <summary>Замечания списка и его строк</summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>();
            if (rows.Count == 0)
                issues.Add(Error(nameof(rows), "Список ИИ пуст: мобу нечего выбрать, на его ходу бой уйдёт в «Отказ»."));

            var keys = new HashSet<string>(StringComparer.Ordinal);
            var total = 0L;
            for (var i = 0; i < rows.Count; i++)
            {
                var path = $"{nameof(rows)}[{i}]";
                issues.AddNested(path, rows[i]);
                if (!string.IsNullOrEmpty(rows[i].Key) && !keys.Add(rows[i].Key))
                    issues.Add(Error(path, $"Ключ «{rows[i].Key}» повторяется: по нему находится только первая строка."));
                total += rows[i].Weight;
            }

            if (total > AiRow.MaxTotalWeight)
                issues.Add(Error(nameof(rows),
                    $"Сумма весов — {total}, а нужно не больше {AiRow.MaxTotalWeight}: выбор строки — одна кость боя."));
            return issues;
        }

        private static SelfCheckIssue Error(string field, string message) =>
            new(field, SelfCheckIssueKind.Error, message);
    }
}
#endif
