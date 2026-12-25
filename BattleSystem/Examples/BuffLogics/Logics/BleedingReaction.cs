using System;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.BuffLogics.Abstractions;
using Vortex.BattleSystem.Examples.BuffLogics.Controllers;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.BuffLogics.Logics
{
    /// <summary>
    /// Реакция «кровотечение бьёт»: на волну начала хода носителя ставит баффу дочерний кадр «периодический урон». Урон
    /// снимает <see cref="Bleeding"/> того же баффа.
    /// </summary>
    [Serializable, Preserve]
    public sealed partial class BleedingReaction : BuffReaction
    {
        /// <summary>Описание реакции</summary>
        public override string Description => "Начало хода носителя — кровотечение наносит урон.";

        /// <summary>
        /// Поставить кадр «периодический урон» и засчитать срабатывание, даже если защита погасит урон целиком: ход
        /// начинает носитель
        /// </summary>
        /// <param name="context">Вход реакции основы</param>
        /// <param name="own">Свой бафф</param>
        /// <param name="owner">Его носитель</param>
        /// <exception cref="InvalidOperationException">Основа отклонила дочерний кадр</exception>
        private protected override void RespondForOwner(in ReactionContext context, TraitInstance own,
            ExamplePawn owner)
        {
            BuffFrameController.Place(in context, own, ExampleCallKinds.PeriodicDamage, null);
            BuffFrameController.PlaceTriggered<Bleeding>(in context, own);
        }
    }
}
