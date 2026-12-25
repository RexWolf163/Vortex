using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Vortex.BattleSystem.Examples.BattleUi.Config;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.ImpactRules.Model;

namespace Vortex.BattleSystem.Examples.BattleUi.Controllers
{
    /// <summary>Тексты чисел способности: блоки «иконка — текст» и описание с подставленными числами групп</summary>
    public static class AbilityTextController
    {
        /// <summary>Ключ группы в описании — <c>{ключ}</c></summary>
        private static readonly Regex KeyPattern = new(@"\{([^{}]+)\}");

        /// <summary>
        /// Блоки способности: группы с иконкой, у которых есть хоть одно число, в порядке групп. Бафф группы
        /// накладывается с её условием (<see cref="AbilityValueGroup.Condition"/>) — в блоке число условия, а не группы
        /// </summary>
        /// <param name="groups">Группы</param>
        /// <param name="values">Числа способности</param>
        public static List<(AbilityValueGroup Group, string Text)> GetBlocks(AbilityValueGroups groups,
            IReadOnlyList<AbilityValue> values)
        {
            var blocks = new List<(AbilityValueGroup, string)>();
            foreach (var group in groups.Groups)
            {
                if (group.Icon == null)
                    continue;
                var numbers = Collect(groups, group, values);
                if (numbers.Count == 0)
                    continue;
                var conditions = values.Where(group.IsCondition).Select(value => value.Number).ToList();
                blocks.Add((group, conditions.Count > 0
                    ? Join(conditions, group.ConditionTemplate, group.IsCollapsed)
                    : Join(numbers, group.Template, group.IsCollapsed)));
            }

            return blocks;
        }

        /// <summary>
        /// Подставить в описание числа групп. Группы нет или у способности нет её чисел — <c>{ключ}</c> остаётся в тексте
        /// </summary>
        /// <param name="text">Переведённое описание</param>
        /// <param name="groups">Группы</param>
        /// <param name="values">Числа способности</param>
        /// <param name="missing">Ключи, которые остались в тексте</param>
        public static string Describe(string text, AbilityValueGroups groups, IReadOnlyList<AbilityValue> values,
            out List<string> missing)
        {
            var left = new List<string>();
            var result = KeyPattern.Replace(text, match =>
            {
                var group = groups.Groups.FirstOrDefault(entry => entry.Key == match.Groups[1].Value);
                var numbers = group != null ? Collect(groups, group, values) : new List<long>();
                if (numbers.Count > 0)
                    return Join(numbers, "{0}", group.IsCollapsed);
                left.Add(match.Groups[1].Value);
                return match.Value;
            });
            missing = left;
            return result;
        }

        /// <summary>
        /// Соединить числа через «+». Дробная часть отбрасывается — как у урона и лечения, которые показывает бой
        /// </summary>
        /// <param name="numbers">Числа ×100</param>
        /// <param name="template">Вид одного числа; <c>{0}</c> — число</param>
        /// <param name="isCollapsed">
        /// Равные подряд — один раз с множителем: «2x12». Равенство — по выведенному числу
        /// </param>
        public static string Join(IReadOnlyList<long> numbers, string template, bool isCollapsed)
        {
            var text = new StringBuilder();
            for (var i = 0; i < numbers.Count;)
            {
                var shown = numbers[i] / FixedPoint.Scale;
                var count = 1;
                while (isCollapsed && i + count < numbers.Count && numbers[i + count] / FixedPoint.Scale == shown)
                    count++;
                if (i > 0)
                    text.Append('+');
                if (count > 1)
                    text.Append(count).Append('x');
                text.AppendFormat(template, shown);
                i += count;
            }

            return text.ToString();
        }

        private static List<long> Collect(AbilityValueGroups groups, AbilityValueGroup group,
            IReadOnlyList<AbilityValue> values) =>
            values.Where(value => groups.Find(value) == group).Select(value => value.Number).ToList();
    }
}
