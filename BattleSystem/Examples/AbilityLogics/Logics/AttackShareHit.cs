using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.AbilityLogics.Controllers;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Logics
{
    /// <summary>
    /// Удар долей обычной атаки: параметры урона — у первой способности пешки, здесь только доля. В первой способности
    /// не ставится.
    /// </summary>
    /// <remarks>Имя поля заморожено: на нём держатся данные пресетов.</remarks>
    [Serializable, Preserve]
    public sealed class AttackShareHit : AbilityHit, IValueRequirement
    {
        [SerializeField, Min(0), Tooltip("Доля обычной атаки, целые проценты: вся атака = 100, больше — можно.")]
        private int sharePercent = 100;

        /// <summary>Описание удара с текущей долей</summary>
        public override string Description => $"Удар: {sharePercent} % обычной атаки.";

        /// <summary>Доля не меньше 0</summary>
        void IValueRequirement.CheckValues(List<ValueProblem> problems) =>
            LogicRequirementController.AddProblem(problems, nameof(sharePercent), GetShareProblem(sharePercent));

        /// <summary>Параметры обычной атаки владельца</summary>
        /// <param name="attacker">Пешка-владелец способности</param>
        /// <exception cref="InvalidOperationException">
        /// Первая способность пешки — не обычная атака или собрана неверно
        /// </exception>
        protected internal override HitMeasure GetMeasure(ExamplePawn attacker) => PawnBasicAttack.GetMeasure(attacker);

        /// <summary>Доля обычной атаки, целые проценты</summary>
        protected internal override int SharePercent => sharePercent;
    }
}
