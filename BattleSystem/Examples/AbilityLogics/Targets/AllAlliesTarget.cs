using System;
using System.Collections.Generic;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.AbilityLogics.Controllers;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Targets
{
    /// <summary>Вид цели «все союзники с героем»: все живые пешки своей стороны</summary>
    [Serializable, Preserve]
    public sealed class AllAlliesTarget : TargetKind
    {
        /// <summary>Описание вида</summary>
        public override string Description => "Все живые союзники вместе с героем.";

        /// <summary>Состав следует из положения в бою</summary>
        public override TargetChoice Choice => TargetChoice.Automatic;

        /// <summary>Вся своя сторона</summary>
        public override TargetZones Zones => TargetZones.Hero | TargetZones.OtherAllies;

        /// <summary>Только живые</summary>
        public override bool AllowsDead => false;

        /// <summary>Все живые пешки своей стороны вместе с героем</summary>
        /// <param name="query">Герой и стороны боя</param>
        protected internal override IReadOnlyList<ExamplePawn> GetAllowed(in TargetQuery query) =>
            TargetsController.GetLiving(query.OwnSide);

        /// <summary>То же, что допустимые: выбор на вид не влияет</summary>
        /// <param name="query">Герой и стороны боя</param>
        /// <param name="selected">Выбор игрока; не читается</param>
        protected internal override IReadOnlyList<ExamplePawn> Resolve(in TargetQuery query,
            IReadOnlyList<ExamplePawn> selected) => GetAllowed(query);
    }
}
