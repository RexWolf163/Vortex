#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.BuffLogics.Logics
{
    /// <summary>
    /// Самопроверка видов, выбранных у логики: должны быть выбраны ровно те, на которых она работает. Какие это виды,
    /// называет сама логика.
    /// </summary>
    internal static class BuffKindSelfCheck
    {
        /// <summary>
        /// Выбраны все нужные виды и ни одного другого. Незаданный список, пустые строки и повторы называет самопроверка
        /// основы — здесь они пропущены
        /// </summary>
        /// <param name="issues">Замечания — дописываются в конец</param>
        /// <param name="field">Имя поля со списком видов</param>
        /// <param name="selected">Выбранные виды; пустой список — не выбран ни один из нужных</param>
        /// <param name="required">Нужные виды</param>
        internal static void Check(List<SelfCheckIssue> issues, string field, IEnumerable<string> selected,
            params string[] required)
        {
            if (selected == null)
                return;

            var extra = new HashSet<string>(selected, StringComparer.Ordinal);
            extra.RemoveWhere(string.IsNullOrEmpty);
            foreach (var kind in required)
                if (!extra.Remove(kind))
                    issues.Add(new SelfCheckIssue(field, SelfCheckIssueKind.Error, $"Вид «{kind}» не выбран."));
            foreach (var kind in extra)
                issues.Add(new SelfCheckIssue(field, SelfCheckIssueKind.Error, $"Вид «{kind}» логике не подходит."));
        }
    }
}
#endif
