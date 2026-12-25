using System;
using System.Collections.Generic;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.BuffLogics.Abstractions;
using Vortex.BattleSystem.Examples.Vocabulary;

namespace Vortex.BattleSystem.Examples.BuffLogics.Logics
{
    /// <summary>
    /// Срок баффа в получениях урона: единицу тратит удар или периодический урон, который снял носителю здоровье.
    /// </summary>
    /// <remarks>
    /// Это тот урон, который уменьшают сопротивления. Плата здоровьем за способность и добивание срок не тратят.
    /// </remarks>
    [Serializable, Preserve]
    public sealed class HitsDuration : BuffDuration
    {
        private static readonly string[] Kinds = { ExampleCallKinds.Hit, ExampleCallKinds.PeriodicDamage };

        /// <summary>Описание срока с текущей настройкой</summary>
        public override string Description => $"Срок: получений урона — {Count}.";

        /// <summary>Удар и периодический урон</summary>
        internal override IReadOnlyList<string> FrameKinds => Kinds;

        /// <summary>Уклонение и урон, погашенный целиком, срок не тратят</summary>
        internal override bool NeedsHealthLoss => true;
    }
}
