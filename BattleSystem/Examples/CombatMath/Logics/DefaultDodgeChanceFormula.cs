using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.CombatMath.Abstractions;
using Vortex.BattleSystem.ImpactRules.Model;

namespace Vortex.BattleSystem.Examples.CombatMath.Logics
{
    /// <summary>
    /// Комплектная формула шанса уклонения: удача цели × коэффициент, вниз до целого процента, плюс прибавки и поправка.
    /// </summary>
    /// <remarks>
    /// Имена типа и поля заморожены данными ассета: перенос и переименование — только с <c>[MovedFrom]</c> и
    /// <c>[FormerlySerializedAs]</c>.
    /// </remarks>
    [Serializable, Preserve]
    public sealed class DefaultDodgeChanceFormula : DodgeChanceFormula
    {
        /// <summary>Делитель удачи: удача и коэффициент — по 10²</summary>
        private const decimal LuckDivisor = (decimal)FixedPoint.Scale * FixedPoint.Scale;

        [SerializeField, Tooltip("Процентов уклонения за единицу удачи, ×100: 50 — это 0,5. Не меньше 0.")]
        private int coefficient = 50;

        /// <summary>Описание правила с текущим коэффициентом</summary>
        public override string Description =>
            $"Шанс уклонения, % = вниз(удача × {CoefficientText.Of(coefficient)}) + прибавки + поправка.";

        /// <inheritdoc />
        protected internal override int Calculate(long luck, int additions, int adjustment) =>
            (int)(Math.Floor((decimal)luck * coefficient / LuckDivisor) + additions + adjustment);

        /// <inheritdoc />
        protected internal override IEnumerable<(string Field, string Message)> Violations()
        {
            if (coefficient < 0)
                yield return (nameof(coefficient), $"Коэффициент уклонения {coefficient} — должен быть не меньше 0.");
        }
    }
}
