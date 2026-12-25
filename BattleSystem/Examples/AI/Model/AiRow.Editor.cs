#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.Core.ConditionsLogic.Model;
using Vortex.Unity.ConditionsLogic.Model;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.AI.Model
{
    /// <summary>
    /// Редакторная часть строки списка: заголовок и самопроверка — ключ, вес, условия и ИИ заданы, затем их собственные
    /// замечания.
    /// </summary>
    public sealed partial class AiRow : ISelfCheck
    {
        /// <summary>Заголовок строки в списке инспектора</summary>
        /// <remarks>Имя задано строкой в атрибуте списка</remarks>
        private string Title => $"{(string.IsNullOrEmpty(key) ? "без ключа" : key)} — вес {weight}, условий " +
                                $"{conditions.Conditions.Count}, {(ai == null ? "ИИ не выбран" : ai.GetType().Name)}";

        /// <summary>Замечания строки</summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>();
            if (string.IsNullOrEmpty(key))
                issues.Add(Error(nameof(key), "Ключ строки не задан: моб не запомнит свой ИИ."));
            if (weight < MinWeight)
                issues.Add(Error(nameof(weight), $"Вес {weight} меньше {MinWeight}."));

            CheckConditions(issues, nameof(conditions), conditions.Conditions);

            if (ai == null)
                issues.Add(Error(nameof(ai), "ИИ не выбран или его тип не найден (класс перенесён без [MovedFrom] или " +
                                             "выключена сборка)."));
            else
                issues.AddNested(nameof(ai), ai);
            return issues;
        }

        /// <summary>Условия и вложенные в составное: сами они своих вложенных не проверяют</summary>
        private static void CheckConditions(List<SelfCheckIssue> issues, string field,
            IReadOnlyList<ConditionLogic> group)
        {
            for (var i = 0; i < group.Count; i++)
            {
                var path = $"{field}.conditions[{i}]";
                if (group[i] == null)
                    issues.Add(Error(path, "Условие не выбрано или его тип не найден (класс перенесён без [MovedFrom] " +
                                           "или выключена сборка)."));
                else if (group[i] is LogicGateCondition gate)
                    CheckConditions(issues, path, gate.Conditions);
                else
                    issues.AddNested(path, group[i]);
            }
        }

        private static SelfCheckIssue Error(string field, string message) =>
            new(field, SelfCheckIssueKind.Error, message);
    }
}
#endif
