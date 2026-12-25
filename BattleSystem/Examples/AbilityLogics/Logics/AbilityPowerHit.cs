using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.AbilityLogics.Controllers;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.CombatMath.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Logics
{
    /// <summary>
    /// Удар долей силы способностей: тип урона и доля — здесь, обычная атака пешки на него не влияет. В первой
    /// способности не ставится.
    /// </summary>
    /// <remarks>Имена полей заморожены: на них держатся данные пресетов.</remarks>
    [Serializable, Preserve]
    public sealed partial class AbilityPowerHit : AbilityHit, IValueRequirement
    {
        /// <summary>Множитель силы ×1, целые проценты: силу меняет только доля</summary>
        private const int WholePower = 100;

        [SerializeField, Tooltip("Тип урона из настроек «Математика боя».")]
        private DamageType damageType = new();

        [SerializeField, Min(0), Tooltip("Доля урона от силы способностей, целые проценты: 100 = ×1, больше — можно.")]
        private int sharePercent = 100;

        /// <summary>Описание удара с текущей долей</summary>
        public override string Description => $"Удар: {sharePercent} % от силы способностей.";

        /// <summary>Тип урона определён, доля не меньше 0</summary>
        void IValueRequirement.CheckValues(List<ValueProblem> problems)
        {
            LogicRequirementController.AddProblem(problems, nameof(damageType),
                HitMeasure.GetDamageTypeProblem(damageType));
            LogicRequirementController.AddProblem(problems, nameof(sharePercent), GetShareProblem(sharePercent));
        }

        /// <summary>Сила способностей с множителем ×1 и тип урона из поля</summary>
        /// <param name="attacker">Не читается</param>
        /// <exception cref="ArgumentException">Тип урона не определён</exception>
        protected internal override HitMeasure GetMeasure(ExamplePawn attacker) =>
            new(ExampleParameterKeys.Ability, damageType, WholePower);

        /// <summary>Доля урона от силы способностей, целые проценты</summary>
        protected internal override int SharePercent => sharePercent;
    }
}
