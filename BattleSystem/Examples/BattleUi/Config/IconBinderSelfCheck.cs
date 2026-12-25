#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using Vortex.Core.DatabaseSystem.Bus;
using Vortex.Core.DatabaseSystem.Model;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.BattleUi.Config
{
    /// <summary>
    /// Общая самопроверка списков «запись → иконка»: у записи одна строка, и запись существует
    /// </summary>
    internal static class IconBinderSelfCheck
    {
        /// <summary>Повторы записи и строки на записи, которых нет в базе</summary>
        /// <param name="ids">Записи по порядку строк</param>
        /// <param name="field">Поле списка — для пути замечания</param>
        /// <typeparam name="T">Тип записи</typeparam>
        internal static IReadOnlyList<SelfCheckIssue> Check<T>(IEnumerable<string> ids, string field) where T : Record
        {
            var issues = new List<SelfCheckIssue>();
            var known = Database.GetRecords<T>().Select(record => record.GuidPreset).ToHashSet();
            var used = new HashSet<string>();
            var index = 0;
            foreach (var id in ids)
            {
                var path = $"{field}[{index++}]";
                if (!known.Contains(id))
                    issues.Add(new SelfCheckIssue(path, SelfCheckIssueKind.Error, $"Записи «{id}» нет: строка лишняя."));
                else if (!used.Add(id))
                    issues.Add(new SelfCheckIssue(path, SelfCheckIssueKind.Error,
                        $"Повтор записи {id}: в бою берётся первая строка."));
            }

            return issues;
        }
    }
}
#endif
