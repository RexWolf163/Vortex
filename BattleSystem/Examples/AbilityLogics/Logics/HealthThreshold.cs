using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.AbilityLogics.Controllers;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Logics
{
    /// <summary>
    /// Условие «порог здоровья»: логика под ним действует на цель, у которой здоровья строго меньше этой доли максимума.
    /// В какой момент смотреть на здоровье, решает она сама.
    /// </summary>
    /// <remarks>Имя поля заморожено: на нём держатся данные пресетов.</remarks>
    [Serializable, Preserve]
    public sealed class HealthThreshold : LogicCondition
    {
        [SerializeField, Range(TargetStateController.MinThresholdPercent, TargetStateController.MaxThresholdPercent),
         Tooltip("Порог здоровья цели, целые проценты максимума; действует строго ниже.")]
        private int percent = 50;

        /// <summary>Описание условия с текущим числом</summary>
        public override string Description => $"Логика ниже действует, если здоровье цели меньше {percent} %.";

        /// <inheritdoc />
        internal override ConditionKinds Kind => ConditionKinds.HealthThreshold;

        /// <summary>Порог, целые проценты максимума</summary>
        internal override int Percent => percent;

        /// <summary>Порог от 1 до 100</summary>
        private protected override void CheckValues(List<ValueProblem> problems) =>
            LogicRequirementController.CheckRange(problems, nameof(percent), "Порог здоровья, %", percent,
                TargetStateController.MinThresholdPercent, TargetStateController.MaxThresholdPercent);
    }
}
