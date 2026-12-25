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
    /// каждая скобка не меньше 0. От готового урона остаётся: урон × те же две скобки сопротивлений, вниз до целого.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Округление одно, в конце: до него числа перемножаются целыми, без потери точности. Готовый урон округлён
    /// дважды — когда его посчитали и здесь, поэтому он бывает меньше такого же прямого удара.</item>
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

        /// <summary>Делитель готового урона, 10⁶: урон и два сопротивления — по 10²</summary>
        private const decimal ResistedDivisor = FixedPoint.Scale * PercentFactor.One * PercentFactor.One;

        [SerializeField, Tooltip("Коэффициент ×100: 100 — это 1, урон равен силе; 10 — это 0,1. Больше 0.")]
        private int coefficient = 100;

        /// <summary>Описание правила с текущим коэффициентом</summary>
        public override string Description =>
            $"Урон = вниз({CoefficientText.Of(coefficient)} × сила × множитель × доля × множитель крита × " +
            "(1 + усиление типа) × (1 + усиление любого урона) × (1 − сопротивление типу) × " +
            "(1 − сопротивление любому урону)). Каждая скобка не меньше 0. Готовый урон (кровотечение) уменьшают только " +
            "две скобки сопротивлений.";

        /// <inheritdoc />
        protected internal override long Calculate(in DamageInput input)
        {
            var product = (decimal)coefficient * input.Power *
                          input.MultiplierPercent * input.SharePercent * input.CritMultiplierPercent *
                          PercentFactor.Of(input.BoostTypedPercent) * PercentFactor.Of(input.BoostAnyPercent) *
                          ResistFactor(input.ResistTypedPercent, input.ResistAnyPercent);
            return (long)Math.Floor(product / Divisor);
        }

        /// <inheritdoc />
        protected internal override long CalculateResisted(in ResistedDamageInput input) =>
            (long)Math.Floor(input.Damage * ResistFactor(input.ResistTypedPercent, input.ResistAnyPercent) /
                             ResistedDivisor);

        /// <summary>Произведение двух скобок сопротивлений, 10⁴ — урон без изменений; одно правило для обоих ответов</summary>
        private static decimal ResistFactor(int typedPercent, int anyPercent) =>
            PercentFactor.Of(-(decimal)typedPercent) * PercentFactor.Of(-(decimal)anyPercent);

        /// <inheritdoc />
        protected internal override IEnumerable<(string Field, string Message)> Violations()
        {
            if (coefficient <= 0)
                yield return (nameof(coefficient), $"Коэффициент урона {coefficient} — должен быть больше 0.");
        }
    }
}
