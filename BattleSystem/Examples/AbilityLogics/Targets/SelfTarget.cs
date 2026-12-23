using System;
using System.Collections.Generic;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Pawn.Controllers;
using Vortex.BattleSystem.Examples.Pawn.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Targets
{
    /// <summary>Вид цели «сам»: живой герой</summary>
    [Serializable, Preserve]
    public sealed class SelfTarget : TargetKind
    {
        /// <summary>Описание вида</summary>
        public override string Description => "Сам герой, пока жив.";

        /// <summary>Состав следует из положения в бою</summary>
        public override TargetChoice Choice => TargetChoice.Automatic;

        /// <summary>Герой</summary>
        public override TargetZones Zones => TargetZones.Hero;

        /// <summary>Только живой</summary>
        public override bool AllowsDead => false;

        /// <summary>Герой, если он жив</summary>
        /// <param name="query">Герой и стороны боя</param>
        protected internal override IReadOnlyList<ExamplePawn> GetAllowed(in TargetQuery query) =>
            query.Hero.IsDead() ? new ExamplePawn[0] : new[] { query.Hero };

        /// <summary>То же, что допустимые: выбор на вид не влияет</summary>
        /// <param name="query">Герой и стороны боя</param>
        /// <param name="selected">Выбор игрока; не читается</param>
        protected internal override IReadOnlyList<ExamplePawn> Resolve(in TargetQuery query,
            IReadOnlyList<ExamplePawn> selected) => GetAllowed(query);
    }
}
