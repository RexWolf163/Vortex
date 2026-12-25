using System;
using System.Collections.Generic;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Examples.BuffLogics.Abstractions;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;

namespace Vortex.BattleSystem.Examples.BuffLogics.Logics
{
    /// <summary>Срок баффа в ходах: единицу тратит конец хода носителя, в том числе пропущенного.</summary>
    /// <remarks>
    /// У наложенного на ходящую пешку срок на 1 больше: конец текущего хода его ещё не тратит. Наложение, поставленное
    /// волной начала хода, исполняется после неё, когда пешка уже ходит, и эту единицу тоже получает.
    /// </remarks>
    [Serializable, Preserve]
    public sealed class TurnsDuration : BuffDuration
    {
        private static readonly string[] Kinds = { ExampleCallKinds.TurnEnd };

        /// <summary>Описание срока с текущей настройкой</summary>
        public override string Description => $"Срок: ходов носителя — {Count}.";

        /// <summary>Конец хода</summary>
        internal override IReadOnlyList<string> FrameKinds => Kinds;

        /// <summary>Здоровье не важно</summary>
        internal override bool NeedsHealthLoss => false;

        /// <summary>Срок из настройки; у ходящей пешки — на 1 больше</summary>
        private protected override int GetStartRemaining(ExamplePawn owner) =>
            ReferenceEquals(BattleBus.CurrentTurn.Pawn, owner) ? Count + 1 : Count;
    }
}
