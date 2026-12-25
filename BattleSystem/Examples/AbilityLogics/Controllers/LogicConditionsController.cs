using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.ImpactRules.Logics;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Controllers
{
    /// <summary>
    /// Связь условий с логиками: на какую логику списка действует каждое условие и верно ли оно стоит. Правила одни для
    /// способности и для баффа. Логик не исполняет.
    /// </summary>
    internal static class LogicConditionsController
    {
        /// <summary>
        /// Условия каждой логики — из слотов прямо над ней. Условие действует на одну ближайшую логику ниже; логика его
        /// понимает, вид над одной логикой не повторяется, а обязательные условия на месте
        /// </summary>
        /// <param name="behaviour">Слоты поведения, по порядку; пустых нет</param>
        /// <param name="violations">Нарушения — дописываются в конец</param>
        /// <returns>Только логики, над которыми стоит хоть одно условие</returns>
        internal static Dictionary<SlotLogic, LogicConditions> Collect(IReadOnlyList<SlotLogic> behaviour,
            List<string> violations)
        {
            var result = new Dictionary<SlotLogic, LogicConditions>();
            var above = new List<LogicCondition>();
            var last = 0;
            for (var i = 0; i < behaviour.Count; i++)
            {
                var logic = behaviour[i];
                if (logic is LogicCondition condition)
                {
                    if (above.Exists(other => other.Kind == condition.Kind))
                        violations.Add($"{Slot(behaviour, i)}: над одной логикой два условия одного вида. Каждое условие " +
                                       "ставьте прямо над своей логикой.");
                    above.Add(condition);
                    last = i;
                    continue;
                }

                // Не условие, но относится к той же логике ниже: связи условий с ней не рвёт
                if (logic is IGoverningLogic)
                    continue;

                CheckConditions(Slot(behaviour, i), logic as IConditionUser, above, violations);
                if (above.Count == 0)
                    continue;
                result[logic] = new LogicConditions(GetPercent(above, ConditionKinds.Chance),
                    GetPercent(above, ConditionKinds.HealthThreshold), GetPercent(above, ConditionKinds.BuffDodge));
                above.Clear();
            }

            if (above.Count > 0)
                violations.Add($"{Slot(behaviour, last)}: ниже нет логики, на которую действует условие.");
            return result;
        }

        /// <summary>
        /// Логика, к которой относится <paramref name="logic"/>: ближайшая ниже, которая сама не относится к другой
        /// </summary>
        /// <param name="behaviour">Слоты поведения, по порядку</param>
        /// <param name="logic">Логика из этих слотов</param>
        /// <returns>null — ниже такой логики нет или слот пуст</returns>
        internal static SlotLogic GetGoverned(IReadOnlyList<SlotLogic> behaviour, IGoverningLogic logic)
        {
            var isBelow = false;
            foreach (var candidate in behaviour)
                if (ReferenceEquals(candidate, logic))
                    isBelow = true;
                else if (isBelow && candidate is not IGoverningLogic)
                    return candidate;
            return null;
        }

        /// <summary>Условия одной логики; над ней их нет — <see cref="LogicConditions.None"/></summary>
        /// <param name="behaviour">Слоты поведения, по порядку; пустых нет</param>
        /// <param name="logic">Логика из этих слотов</param>
        /// <exception cref="InvalidOperationException">Условия стоят неверно: в тексте — все нарушения сразу</exception>
        internal static LogicConditions Get(IReadOnlyList<SlotLogic> behaviour, SlotLogic logic)
        {
            var violations = new List<string>();
            var conditions = Collect(behaviour, violations);
            if (violations.Count > 0)
                throw new InvalidOperationException($"Условия стоят неверно.\n{string.Join("\n", violations)}");
            return conditions.GetValueOrDefault(logic, LogicConditions.None);
        }

        /// <summary>Логика понимает каждое условие над ней, а обязательные для неё есть</summary>
        /// <param name="slot">Слот логики для текста</param>
        /// <param name="user">Логика; null — условий она не понимает</param>
        /// <param name="above">Условия над ней</param>
        /// <param name="violations">Нарушения — дописываются в конец</param>
        private static void CheckConditions(string slot, IConditionUser user, List<LogicCondition> above,
            List<string> violations)
        {
            var allowed = user?.AllowedConditions ?? ConditionKinds.None;
            var missing = user?.RequiredConditions ?? ConditionKinds.None;
            foreach (var condition in above)
            {
                missing &= ~condition.Kind;
                if ((allowed & condition.Kind) == ConditionKinds.None)
                    violations.Add($"{slot}: условие {condition.GetType().Name} в слоте выше на эту логику не действует.");
            }

            if (missing != ConditionKinds.None)
                violations.Add($"{slot}: логике нужно условие {missing} в слоте прямо над ней.");
        }

        private static int? GetPercent(List<LogicCondition> conditions, ConditionKinds kind) =>
            conditions.Find(condition => condition.Kind == kind)?.Percent;

        private static string Slot(IReadOnlyList<SlotLogic> slots, int index) =>
            $"Слот поведения {index} ({slots[index].GetType().Name})";
    }
}
