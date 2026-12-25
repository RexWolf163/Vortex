using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.ImpactRules.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Logics
{
    /// <summary>
    /// Цена долей текущего здоровья, вниз до целого. Потратить можно всё, кроме единицы: оплата не убивает владельца.
    /// </summary>
    /// <remarks>
    /// Когда доля меньше единицы здоровья, цена — 0: 1 % от 99 единиц не стоит ничего. Имя поля заморожено: на нём
    /// держатся данные пресетов.
    /// </remarks>
    [Serializable, Preserve]
    public sealed class HealthSharePrice : HealthCost
    {
        private const int MinPercent = 1;
        private const int MaxPercent = 99;

        [SerializeField, Range(MinPercent, MaxPercent), Tooltip("Доля текущего здоровья, целые проценты; от 1 до 99.")]
        private int percent = MinPercent;

        /// <summary>Описание цены с текущей долей</summary>
        public override string Description => $"Цена: {percent} % текущего здоровья, вниз до целого; остаётся не меньше 1.";

        /// <summary>Доля текущего здоровья, вниз до целого</summary>
        private protected override long GetSum(long health) => health * percent / (100 * FixedPoint.Scale);

        /// <summary>Доля от 1 до 99</summary>
        private protected override void CheckValues(List<ValueProblem> problems) =>
            CheckAmount(problems, nameof(percent), "Цена, доля здоровья, %", percent, MaxPercent);
    }
}
