#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.ImpactRules.Model
{
    public static partial class ParameterMapRules
    {
        /// <summary>Самопроверка карты параметров для пресета наследника: каждое нарушение — ошибка с путём строки</summary>
        /// <param name="issues">Замечания пресета — дописываются в конец</param>
        /// <param name="fieldPath">Путь карты у пресета</param>
        /// <param name="map">Карта параметров</param>
        public static void AddParameterMapIssues(this List<SelfCheckIssue> issues, string fieldPath,
            IReadOnlyList<ParameterDefinition> map)
        {
            foreach (var (path, message) in Violations(map))
                issues.Add(new SelfCheckIssue(fieldPath + path, SelfCheckIssueKind.Error, message));
        }
    }
}
#endif
