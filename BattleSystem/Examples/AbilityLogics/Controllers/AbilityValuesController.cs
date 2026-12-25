using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.AbilityLogics.Logics;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Core.DatabaseSystem.Bus;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Controllers
{
    /// <summary>
    /// Числа способности для показа: опрос её логик по порядку. Сами числа называют логики, здесь — только сбор и общая
    /// форма целого числа.
    /// </summary>
    internal static class AbilityValuesController
    {
        /// <summary>Собрать числа способности: по порядку слотов, цена — в конце</summary>
        /// <param name="ability">Способность</param>
        /// <returns>Новый список; чисел у логик нет — пустой</returns>
        /// <exception cref="ArgumentNullException">Нет способности</exception>
        /// <exception cref="InvalidOperationException">
        /// Черта — не способность, собрана неверно, или у логики нет того, от чего она считает
        /// </exception>
        internal static IReadOnlyList<AbilityValue> Get(TraitInstance ability)
        {
            if (ability == null)
                throw new ArgumentNullException(nameof(ability));
            var values = new List<AbilityValue>();
            foreach (var source in AbilitySlotsController.GetComposition(ability).ValueSources)
                source.CollectValues(ability, values);
            return new ReadOnlyCollection<AbilityValue>(values);
        }

        /// <summary>
        /// Логики баффа, у которых есть число, и эффект, под которым его показывают: свой; своего нет — эффект логики, к
        /// которой относится эта (<see cref="IGoverningLogic"/>); нет и его — первый, который назвал бафф
        /// </summary>
        /// <param name="behaviour">Слоты поведения баффа, по порядку</param>
        /// <returns>Новый список в порядке слотов</returns>
        internal static List<(IBuffValueSource Source, BuffEffect Effect)> GetBuffSources(
            IReadOnlyList<SlotLogic> behaviour)
        {
            var main = GetMainEffect(behaviour);
            var sources = new List<(IBuffValueSource, BuffEffect)>();
            foreach (var logic in behaviour)
                if (logic is IBuffValueSource { HasValue: true } source)
                {
                    var effect = source.Effect;
                    if (effect == BuffEffect.None && logic is IGoverningLogic governing &&
                        LogicConditionsController.GetGoverned(behaviour, governing) is IBuffValueSource governed)
                        effect = governed.Effect;
                    sources.Add((source, effect == BuffEffect.None ? main : effect));
                }

            return sources;
        }

        /// <summary>Дописать целое число: процент, ход, единицу ресурса</summary>
        /// <param name="values">Числа — дописывается в конец</param>
        /// <param name="logic">Логика, чьё число</param>
        /// <param name="value">Целое, не ×100</param>
        internal static void AddWhole(List<AbilityValue> values, SlotLogic logic, long value) =>
            values.Add(new AbilityValue(logic.GetType(), value * FixedPoint.Scale));

        /// <summary>
        /// Дописать число условия и то, к чему оно относится: первый эффект баффа, который накладывает логика под ним
        /// </summary>
        /// <param name="values">Числа — дописывается в конец</param>
        /// <param name="ability">Способность, в поведении которой стоит условие</param>
        /// <param name="condition">Условие</param>
        internal static void AddCondition(List<AbilityValue> values, TraitInstance ability, LogicCondition condition)
        {
            var governed = LogicConditionsController.GetGoverned(AbilitySlotsController.GetBehaviour(ability), condition);
            var effect = governed is ApplyBuff buff
                ? GetMainEffect(Database.GetRecord<BuffDefinition>(buff.BuffId).Behaviour.Slots)
                : BuffEffect.None;
            values.Add(new AbilityValue(condition.GetType(), condition.Percent * FixedPoint.Scale,
                governedEffect: effect));
        }

        /// <summary>Первый эффект, который назвал бафф; ни одного — <see cref="BuffEffect.None"/></summary>
        /// <param name="behaviour">Слоты поведения баффа, по порядку</param>
        private static BuffEffect GetMainEffect(IReadOnlyList<SlotLogic> behaviour)
        {
            foreach (var logic in behaviour)
                if (logic is IBuffValueSource source && source.Effect != BuffEffect.None)
                    return source.Effect;
            return BuffEffect.None;
        }
    }
}
