using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.AbilityLogics.Controllers;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.CombatMath.Bus;
using Vortex.BattleSystem.Examples.Pawn.Controllers;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Controllers;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Logics
{
    /// <summary>
    /// Лечение: живой цели — доля её максимума здоровья с учётом модификаторов получаемого лечения. Павшую не лечит.
    /// </summary>
    /// <remarks>
    /// Выше максимума здоровье не пускает предел ресурса, не эта логика. Имя поля заморожено: на нём держатся данные
    /// пресетов.
    /// </remarks>
    [Serializable, Preserve]
    public sealed class HealTarget : SupportLogic, IAbilityValueSource
    {
        [SerializeField, Range(RecoveryController.MinPercent, RecoveryController.MaxPercent),
         Tooltip("Доля максимума здоровья цели, целые проценты.")]
        private int percent = 10;

        /// <summary>Описание лечения с текущей долей</summary>
        public override string Description => $"Поддержка: живой цели — {percent} % максимума здоровья.";

        /// <summary>Доля от 1 до 100</summary>
        private protected override void CheckValues(List<ValueProblem> problems) =>
            LogicRequirementController.CheckRange(problems, nameof(percent), "Доля максимума здоровья, %", percent,
                RecoveryController.MinPercent, RecoveryController.MaxPercent);

        /// <summary>Доля максимума здоровья</summary>
        void IAbilityValueSource.CollectValues(TraitInstance ability, List<AbilityValue> values) =>
            AbilityValuesController.AddWhole(values, this,percent);

        /// <summary>Вылечить живую цель</summary>
        private protected override void Support(ExamplePawn target, in CapsuleContext context)
        {
            if (target.IsDead())
                return;
            var health = target.GetParameter(ExampleParameterKeys.Hp);
            var maximum = target.GetParameter(ExampleParameterKeys.HpMax).ValueInFrame();
            health.WriteValueTarget(health.ValueInFrame() + CombatMathBus.GetHealing(target, maximum, percent), context);
        }
    }
}
