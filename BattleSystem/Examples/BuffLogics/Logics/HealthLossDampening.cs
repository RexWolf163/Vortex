using System;
using UnityEngine;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.BuffLogics.Abstractions;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.ImpactRules.Model;

namespace Vortex.BattleSystem.Examples.BuffLogics.Logics
{
    /// <summary>
    /// Гашение потери здоровья: на сколько процентов меньше теряет носитель. Когда гасить, решает
    /// <see cref="HealthLossDampeningReaction"/> того же баффа.
    /// </summary>
    /// <remarks>
    /// Шанс — отдельное условие в слоте прямо над этой логикой; условия нет — гасит всегда. Сила из способности здесь не
    /// нужна. Имя поля заморожено: на нём держатся данные пресетов.
    /// </remarks>
    [Serializable, Preserve]
    public sealed partial class HealthLossDampening : SlotLogic, IConditionUser, ITriggeredLogic
    {
        /// <summary>Показатель события пробы: шанс погасить потерю здоровья, целые проценты</summary>
        public const string ChanceKey = "buff.chance.health-loss-dampening";

        private const int MinPercent = 1;
        private const int MaxPercent = 100;

        [SerializeField, Range(MinPercent, MaxPercent),
         Tooltip("На сколько меньше потеря здоровья, целые проценты; 100 — здоровье не снижается.")]
        private int percent = MaxPercent;

        /// <summary>Шанс</summary>
        ConditionKinds IConditionUser.AllowedConditions => ConditionKinds.Chance;

        /// <summary>Обязательных нет</summary>
        ConditionKinds IConditionUser.RequiredConditions => ConditionKinds.None;

        /// <summary>Срабатывание — каждая погашенная потеря</summary>
        bool ITriggeredLogic.HasTriggers => true;

        /// <summary>Источник — любой: в кадре логика не исполняется, её число читает реакция</summary>
        public override Type SourceType => null;

        /// <summary>Цель — пешка образца: носитель баффа</summary>
        public override Type TargetType => typeof(ExamplePawn);

        /// <summary>Описание с текущей настройкой</summary>
        public override string Description => $"Носитель теряет здоровья на {percent} % меньше.";

        /// <summary>Что останется от изменения здоровья; часть меньше единицы не теряется</summary>
        /// <param name="change">Изменение здоровья ×100, меньше 0</param>
        /// <returns>Изменение ×100, целые единицы, не больше 0</returns>
        internal long Dampen(long change) =>
            change * (MaxPercent - percent) / (MaxPercent * FixedPoint.Scale) * FixedPoint.Scale;
    }
}
