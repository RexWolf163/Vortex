using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.AbilityLogics.Controllers;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Pawn.Controllers;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Controllers;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Logics
{
    /// <summary>
    /// Восстановление маны: живой цели — доля её максимума маны, вниз до целого. Модификаторы лечения не действуют.
    /// </summary>
    /// <remarks>
    /// Выше максимума ману не пускает предел ресурса, не эта логика. Имя поля заморожено: на нём держатся данные
    /// пресетов.
    /// </remarks>
    [Serializable, Preserve]
    public sealed class RestoreMana : SupportLogic, IAbilityValueSource
    {
        [SerializeField, Range(RecoveryController.MinPercent, RecoveryController.MaxPercent),
         Tooltip("Доля максимума маны цели, целые проценты.")]
        private int percent = 10;

        /// <summary>Описание восстановления с текущей долей</summary>
        public override string Description => $"Поддержка: живой цели — {percent} % максимума маны.";

        /// <summary>Доля от 1 до 100</summary>
        private protected override void CheckValues(List<ValueProblem> problems) =>
            LogicRequirementController.CheckRange(problems, nameof(percent), "Доля максимума маны, %", percent,
                RecoveryController.MinPercent, RecoveryController.MaxPercent);

        /// <summary>Доля максимума маны</summary>
        void IAbilityValueSource.CollectValues(TraitInstance ability, List<AbilityValue> values) =>
            AbilityValuesController.AddWhole(values, this,percent);

        /// <summary>Вернуть ману живой цели</summary>
        private protected override void Support(ExamplePawn target, in CapsuleContext context)
        {
            if (target.IsDead())
                return;
            var mana = target.GetParameter(ExampleParameterKeys.Mana);
            mana.WriteValueTarget(
                mana.ValueInFrame() + RecoveryController.GetShare(target, ExampleParameterKeys.ManaMax, percent), context);
        }
    }
}
