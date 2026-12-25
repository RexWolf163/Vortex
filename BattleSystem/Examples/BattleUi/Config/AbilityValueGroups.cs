using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
#if UNITY_EDITOR
using Vortex.Unity.DataTestsSystem.SelfCheck;
#endif

namespace Vortex.BattleSystem.Examples.BattleUi.Config
{
    /// <summary>
    /// Как показывать числа способностей: группы по порядку блоков на экране. Число без группы не показывается
    /// </summary>
    [CreateAssetMenu(menuName = "BattleGame/Battle Ability Value Groups")]
    public class AbilityValueGroups : ScriptableObject
#if UNITY_EDITOR
        , ISelfCheck
#endif
    {
        [SerializeField] private AbilityValueGroup[] groups = new AbilityValueGroup[0];

        /// <summary>Группы; их порядок — порядок блоков</summary>
        public IReadOnlyList<AbilityValueGroup> Groups => groups;

        /// <summary>Группа числа; ни в одну не входит — <c>null</c></summary>
        /// <param name="value">Число способности</param>
        public AbilityValueGroup Find(AbilityValue value) =>
            groups.FirstOrDefault(group => group.Links.Any(link => link.IsFor(value)));

#if UNITY_EDITOR
        /// <summary>
        /// Самопроверка для Data Tests: пустой ключ и его повтор, вид числа без <c>{0}</c>, логика или условие, которых
        /// нет, и число, которое входит в группы дважды
        /// </summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>();
            var keys = new HashSet<string>();
            var used = new HashSet<string>();
            var logics = AbilityValueGroup.Link.GetLogics();
            var conditions = AbilityValueGroup.GetConditions();
            for (var i = 0; i < groups.Length; i++)
            {
                var group = groups[i];
                var field = $"{nameof(groups)}[{i}]";
                void Report(string message) => issues.Add(new SelfCheckIssue(field, SelfCheckIssueKind.Error, message));
                if (string.IsNullOrWhiteSpace(group.Key))
                    Report("У группы нет ключа.");
                else if (!keys.Add(group.Key))
                    Report($"Повтор ключа «{group.Key}»: в описании берётся первая группа.");
                if (!group.Template.Contains("{0}"))
                    Report($"Вид числа «{group.Template}» без {{0}}: число не выводится.");
                if (!string.IsNullOrEmpty(group.Condition))
                {
                    if (!conditions.ContainsValue(group.Condition))
                        Report($"Условия «{group.Condition}» нет.");
                    if (!group.ConditionTemplate.Contains("{0}"))
                        Report($"Вид числа условия «{group.ConditionTemplate}» без {{0}}: число не выводится.");
                }

                foreach (var link in group.Links)
                {
                    if (!logics.Contains(link.Logic))
                        Report($"Логики с числом «{link.Logic}» нет.");
                    if (!used.Add(link.ToString()))
                        Report($"Число «{link}» уже есть в группе: берётся первая.");
                }
            }

            return issues;
        }
#endif
    }
}
