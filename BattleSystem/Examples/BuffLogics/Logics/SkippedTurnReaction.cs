using System;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Examples.Battle.Turns;
using Vortex.BattleSystem.Examples.BuffLogics.Abstractions;
using Vortex.BattleSystem.Examples.BuffLogics.Controllers;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.BuffLogics.Logics
{
    /// <summary>
    /// Реакция «ход пропущен»: конец хода, который носитель пропустил, — срабатывание блокировки. Тратит счётчик
    /// <see cref="TriggersDuration"/>, который стоит над блокировкой в том же баффе.
    /// </summary>
    /// <remarks>
    /// Ставится со счётчиком всегда; если он стоит над другой логикой, ничего не делает. Ход, который носитель начал
    /// свободным, срабатыванием не считается: блокировка, наложенная посреди него, подействует со следующего. Блокирующих
    /// баффов несколько — пропущенный ход тратит счётчик каждого, в том числе наложенного, когда решение о пропуске уже
    /// принято.
    /// </remarks>
    [Serializable, Preserve]
    public sealed partial class SkippedTurnReaction : BuffReaction
    {
        /// <summary>Описание реакции</summary>
        public override string Description => "Носитель пропустил ход из-за блокировки — срабатывание баффа.";

        /// <summary>Засчитать срабатывание, если ход пропущен, а счётчик стоит над блокировкой</summary>
        /// <param name="context">Вход реакции основы</param>
        /// <param name="own">Свой бафф</param>
        /// <param name="owner">Его носитель</param>
        /// <exception cref="InvalidOperationException">Основа отклонила дочерний кадр</exception>
        private protected override void RespondForOwner(in ReactionContext context, TraitInstance own,
            ExamplePawn owner)
        {
            if (BattleBus.CurrentTurn.Kind == TurnKind.Skip)
                BuffFrameController.PlaceTriggered<MarkBuff>(in context, own);
        }
    }
}
