#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.ImpactRules.Model
{
    public static partial class CounterKeyRules
    {
        /// <summary>Самопроверка ключей счётчиков для пресета наследника: каждое нарушение — ошибка с путём строки</summary>
        /// <param name="issues">Замечания пресета — дописываются в конец</param>
        /// <param name="fieldPath">Путь списка ключей у пресета</param>
        /// <param name="keys">Ключи индивидуальных счётчиков</param>
        public static void AddCounterKeyIssues(this List<SelfCheckIssue> issues, string fieldPath,
            IReadOnlyList<string> keys)
        {
            foreach (var (path, message) in Violations(keys))
                issues.Add(new SelfCheckIssue(fieldPath + path, SelfCheckIssueKind.Error, message));
        }
    }
}
#endif
