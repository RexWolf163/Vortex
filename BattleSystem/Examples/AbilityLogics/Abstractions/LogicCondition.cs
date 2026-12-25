using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.AbilityLogics.Controllers;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Unity.EditorTools.Attributes;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Abstractions
{
    /// <summary>
    /// Условие: одно число, под которым работает ближайшая логика ниже по списку. Само ничего не делает.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Действует ровно на одну логику. Условия разных видов подряд действуют на одну и ту же; двух одного вида
    /// подряд, условия без логики под ним и условия над логикой, которая его не понимает
    /// (<see cref="IConditionUser"/>), разбор не пропустит.</item>
    /// <item>Связь — по порядку слотов одной черты. На события боя условие не отвечает, поэтому порядок ответов и логики
    /// других черт на неё не влияют.</item>
    /// <item>Работает в поведении способности и баффа, в реакциях — нет. Наследники — только в этом пакете.</item>
    /// </list>
    /// </remarks>
    [Serializable, ClassLabel("@GetConditionTitle($property)")]
    public abstract partial class LogicCondition : SlotLogic, IAnsweredKindsRequirement, IValueRequirement,
        IAbilityValueSource, IGoverningLogic
    {
        /// <summary>Только для логик пакета</summary>
        private protected LogicCondition()
        {
        }

        /// <summary>Ни одного: число условия читает логика под ним</summary>
        IReadOnlyList<string> IAnsweredKindsRequirement.RequiredKinds => new string[0];

        /// <summary>Число годно</summary>
        void IValueRequirement.CheckValues(List<ValueProblem> problems) => CheckValues(problems);

        /// <summary>Число условия и эффект баффа, к наложению которого оно относится</summary>
        void IAbilityValueSource.CollectValues(TraitInstance ability, List<AbilityValue> values) =>
            AbilityValuesController.AddCondition(values, ability, this);

        /// <summary>Источник — любой: в бою условие не исполняется</summary>
        public sealed override Type SourceType => null;

        /// <summary>Цель — любая: в бою условие не исполняется</summary>
        public sealed override Type TargetType => null;

        /// <summary>Вид условия</summary>
        internal abstract ConditionKinds Kind { get; }

        /// <summary>Число условия, целые проценты</summary>
        internal abstract int Percent { get; }

        /// <summary>Назвать негодное число; годно — ничего не дописать</summary>
        /// <param name="problems">Расхождения — дописывать в конец</param>
        private protected abstract void CheckValues(List<ValueProblem> problems);
    }
}
