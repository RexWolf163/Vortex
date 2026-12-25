using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Logics
{
    /// <summary>
    /// Цена здоровьем: постоянная сумма. Потратить можно всё, кроме единицы: оплата не убивает владельца.
    /// </summary>
    /// <remarks>Имя поля заморожено: на нём держатся данные пресетов.</remarks>
    [Serializable, Preserve]
    public sealed class HealthPrice : HealthCost
    {
        [SerializeField, Min(1), Tooltip("Сколько здоровья стоит применение, целые единицы; не меньше 1.")]
        private int health = 1;

        /// <summary>Описание цены с текущей суммой</summary>
        public override string Description => $"Цена: {health} здоровья; остаётся не меньше 1.";

        /// <summary>Сумма из настройки</summary>
        private protected override long GetSum(long currentHealth) => health;

        /// <summary>Сумма не меньше 1</summary>
        private protected override void CheckValues(List<ValueProblem> problems) =>
            CheckAmount(problems, nameof(health), "Цена, здоровье", health);
    }
}
