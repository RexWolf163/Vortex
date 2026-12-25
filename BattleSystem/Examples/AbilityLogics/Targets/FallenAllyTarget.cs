using System;
using System.Collections.Generic;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.AbilityLogics.Controllers;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Targets
{
    /// <summary>Вид цели «павший союзник»: одна павшая пешка своей стороны, кроме героя, которую выбирает игрок</summary>
    [Serializable, Preserve]
    public sealed class FallenAllyTarget : TargetKind
    {
        /// <summary>Описание вида</summary>
        public override string Description => "Павший союзник, кроме героя, по выбору игрока.";

        /// <summary>Выбирает игрок</summary>
        public override TargetChoice Choice => TargetChoice.Player;

        /// <summary>Союзники, кроме героя</summary>
        public override TargetZones Zones => TargetZones.OtherAllies;

        /// <summary>Только павшие</summary>
        public override bool AllowsDead => true;

        /// <summary>Павшие союзники, кроме героя</summary>
        /// <param name="query">Герой и стороны боя</param>
        protected internal override IReadOnlyList<ExamplePawn> GetAllowed(in TargetQuery query) =>
            TargetsController.GetFallen(query.OwnSide, query.Hero);

        /// <summary>Выбранные игроком из допустимых</summary>
        /// <param name="query">Герой и стороны боя</param>
        /// <param name="selected">Выбор игрока</param>
        protected internal override IReadOnlyList<ExamplePawn> Resolve(in TargetQuery query,
            IReadOnlyList<ExamplePawn> selected) =>
            TargetsController.GetChosen(GetAllowed(query), selected);
    }
}
