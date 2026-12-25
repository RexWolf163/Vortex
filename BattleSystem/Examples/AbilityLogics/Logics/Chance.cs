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
    /// Условие «шанс»: логика под ним срабатывает с этой вероятностью. Когда и по каким целям бросать, решает она сама.
    /// </summary>
    /// <remarks>Имя поля заморожено: на нём держатся данные пресетов.</remarks>
    [Serializable, Preserve]
    public sealed class Chance : LogicCondition
    {
        [SerializeField,
         Range(LogicRequirementController.MinChancePercent, LogicRequirementController.MaxChancePercent),
         Tooltip("Шанс, целые проценты; 100 — всегда, без броска.")]
        private int percent = 100;

        /// <summary>Описание условия с текущим числом</summary>
        public override string Description => $"Логика ниже срабатывает с шансом {percent} %.";

        /// <inheritdoc />
        internal override ConditionKinds Kind => ConditionKinds.Chance;

        /// <summary>Шанс, целые проценты</summary>
        internal override int Percent => percent;

        /// <summary>Шанс от 1 до 100</summary>
        private protected override void CheckValues(List<ValueProblem> problems) =>
            LogicRequirementController.CheckRange(problems, nameof(percent), "Шанс, %", percent,
                LogicRequirementController.MinChancePercent, LogicRequirementController.MaxChancePercent);
    }
}
