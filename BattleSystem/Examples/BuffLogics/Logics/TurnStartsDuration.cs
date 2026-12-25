using System;
using System.Collections.Generic;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.BuffLogics.Abstractions;
using Vortex.BattleSystem.Examples.Vocabulary;

namespace Vortex.BattleSystem.Examples.BuffLogics.Logics
{
    /// <summary>Срок баффа в началах хода: единицу тратит начало хода носителя, в том числе пропущенного.</summary>
    /// <remarks>
    /// Бафф гаснет в последней волне начала хода: реакции самой волны его ещё видят, а в ходе носителя его уже нет.
    /// Действовать весь ход должен бафф со сроком <see cref="TurnsDuration"/>.
    /// </remarks>
    [Serializable, Preserve]
    public sealed class TurnStartsDuration : BuffDuration
    {
        private static readonly string[] Kinds = { ExampleCallKinds.TurnStart };

        /// <summary>Описание срока с текущей настройкой</summary>
        public override string Description => $"Срок: начал хода носителя — {Count}.";

        /// <summary>Начало хода</summary>
        internal override IReadOnlyList<string> FrameKinds => Kinds;

        /// <summary>Здоровье не важно</summary>
        internal override bool NeedsHealthLoss => false;
    }
}
