using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.CombatMath.Abstractions;

namespace Vortex.BattleSystem.Examples.CombatMath.Logics
{
    /// <summary>
    /// Комплектная формула шанса крита: стандартный шанс плюс прибавки и поправка. Удача атакующего не участвует.
    /// </summary>
    /// <remarks>
    /// Имена типа и поля заморожены данными ассета: перенос и переименование — только с <c>[MovedFrom]</c> и
    /// <c>[FormerlySerializedAs]</c>.
    /// </remarks>
    [Serializable, Preserve]
    public sealed class DefaultCritChanceFormula : CritChanceFormula
    {
        private const int MaxStandardChance = 100;

        [SerializeField, Tooltip("Стандартный шанс крита, целые проценты: 5 — это 5 %. От 0 до 100.")]
        private int standardChance = 5;

        /// <summary>Описание правила с текущим стандартным шансом</summary>
        public override string Description =>
            $"Шанс крита, % = {standardChance} + прибавки + поправка. Удача не участвует.";

        /// <inheritdoc />
        protected internal override int Calculate(long luck, int additions, int adjustment) =>
            checked(standardChance + additions + adjustment);

        /// <inheritdoc />
        protected internal override IEnumerable<(string Field, string Message)> Violations()
        {
            if (standardChance is < 0 or > MaxStandardChance)
                yield return (nameof(standardChance),
                    $"Стандартный шанс крита {standardChance} — должен быть от 0 до {MaxStandardChance}.");
        }
    }
}
