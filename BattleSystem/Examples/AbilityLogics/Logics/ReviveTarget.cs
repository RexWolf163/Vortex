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
using Vortex.BattleSystem.ImpactRules.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Logics
{
    /// <summary>
    /// Воскрешение: павшая цель с заданным шансом поднимается с долей максимума здоровья. Живую не трогает.
    /// </summary>
    /// <remarks>
    /// Доля — вниз до целого, но не меньше единицы: иначе при малом максимуме воскрешённая осталась бы мёртвой.
    /// Модификаторы лечения не действуют. Вид цели должен допускать павших: иначе поднимется только цель, павшая уже
    /// во время применения, — об этом предупредит самопроверка, бой не откажет. В слотах обычно стоит ниже лечения и маны:
    /// тогда поднятая остаётся ровно с заданной долей. Выше — не ошибка: поднятая для них уже живая и получит и их. Двух
    /// воскрешений одной пешки состав способности не пропустит. Имена полей заморожены: на них держатся данные пресетов.
    /// </remarks>
    [Serializable, Preserve]
    public sealed partial class ReviveTarget : SupportLogic
    {
        [SerializeField,
         Range(LogicRequirementController.MinChancePercent, LogicRequirementController.MaxChancePercent),
         Tooltip("Шанс воскресить, целые проценты; 100 — всегда, без броска.")]
        private int chancePercent = 100;

        [SerializeField, Range(RecoveryController.MinPercent, RecoveryController.MaxPercent),
         Tooltip("С какой долей максимума здоровья поднимется цель, целые проценты.")]
        private int percent = 10;

        /// <summary>Описание воскрешения с текущими числами</summary>
        public override string Description =>
            $"Поддержка: павшая цель с шансом {chancePercent} % поднимается с {percent} % максимума здоровья.";

        /// <summary>Шанс воскрешения</summary>
        private protected override string ForecastKey => ImpactNumberKeys.ReviveChance;

        /// <summary>Шанс и доля от 1 до 100</summary>
        private protected override void CheckValues(List<ValueProblem> problems)
        {
            LogicRequirementController.CheckChance(problems, nameof(chancePercent), "Шанс воскресить, %",
                chancePercent);
            LogicRequirementController.CheckRange(problems, nameof(percent), "Доля максимума здоровья, %", percent,
                RecoveryController.MinPercent, RecoveryController.MaxPercent);
        }

        /// <summary>Шанс — для павшей цели; живой воскрешение не касается</summary>
        private protected override long? GetForecast(ExamplePawn target) =>
            target.IsDead() ? chancePercent : null;

        /// <summary>Поднять павшую цель</summary>
        private protected override void Support(ExamplePawn target, in CapsuleContext context)
        {
            if (!target.IsDead())
                return;
            var health = Math.Max(FixedPoint.Scale,
                RecoveryController.GetShare(target, ExampleParameterKeys.HpMax, percent));
            if (CombatMathBus.RollChance(context.Metadata, target, ImpactNumberKeys.ReviveChance, chancePercent,
                    amount: health))
                target.GetParameter(ExampleParameterKeys.Hp).WriteValueTarget(health, context);
        }
    }
}
