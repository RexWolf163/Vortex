using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.CombatMath.Abstractions;
using Vortex.BattleSystem.Examples.CombatMath.Model;
using Vortex.BattleSystem.ImpactRules.Model;

namespace Vortex.BattleSystem.Examples.CombatMath.Logics
{
    /// <summary>
    /// Комплектная формула урона: коэффициент × сила × множитель × доля × множитель крита × (1 + усиление типа) ×
    /// (1 + усиление любого урона) × (1 − сопротивление типу) × (1 − сопротивление любому урону), вниз до целого;
    /// каждая скобка не меньше 0.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Округление одно, в конце: до него числа перемножаются целыми, без потери точности.</item>
    /// <item>Предел расчёта — около 79 миллиардов урона за удар до вычета сопротивлений; больше —
    /// <see cref="OverflowException"/>.</item>
    /// <item>Имена типа и поля заморожены данными ассета: перенос и переименование — только с <c>[MovedFrom]</c> и
    /// <c>[FormerlySerializedAs]</c>.</item>
    /// </list>
    /// </remarks>
    [Serializable, Preserve]
    public sealed class DefaultDamageFormula : DamageFormula
    {
        /// <summary>
        /// Делитель произведения, 10¹⁸: коэффициент и сила — по 10², семь процентных множителей — по 10²
        /// </summary>
        private const decimal Divisor =
            (decimal)FixedPoint.Scale * FixedPoint.Scale *
            PercentFactor.One * PercentFactor.One * PercentFactor.One *
            PercentFactor.One * PercentFactor.One * PercentFactor.One * PercentFactor.One;

        [SerializeField, Tooltip("Коэффициент ×100: 10 — это 0,1. Больше 0.")]
        private int coefficient = 10;

        /// <summary>Описание правила с текущим коэффициентом</summary>
        public override string Description =>
            $"Урон = вниз({CoefficientText.Of(coefficient)} × сила × множитель × доля × множитель крита × " +
            "(1 + усиление типа) × (1 + усиление любого урона) × (1 − сопротивление типу) × " +
            "(1 − сопротивление любому урону)). Каждая скобка не меньше 0.";

        /// <inheritdoc />
        protected internal override long Calculate(in DamageInput input)
        {
            var product = (decimal)coefficient * input.Power *
                          input.MultiplierPercent * input.SharePercent * input.CritMultiplierPercent *
                          PercentFactor.Of(input.BoostTypedPercent) * PercentFactor.Of(input.BoostAnyPercent) *
                          PercentFactor.Of(-(decimal)input.ResistTypedPercent) *
                          PercentFactor.Of(-(decimal)input.ResistAnyPercent);
            return (long)Math.Floor(product / Divisor);
        }

        /// <inheritdoc />
        protected internal override IEnumerable<(string Field, string Message)> Violations()
        {
            if (coefficient <= 0)
                yield return (nameof(coefficient), $"Коэффициент урона {coefficient} — должен быть больше 0.");
        }
    }
}
