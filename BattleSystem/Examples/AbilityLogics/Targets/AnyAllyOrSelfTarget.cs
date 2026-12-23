using System;
using System.Collections.Generic;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.AbilityLogics.Controllers;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Targets
{
    /// <summary>
    /// Вид цели «союзник или сам, живой или павший»: одна пешка своей стороны, которую выбирает игрок, — для лечения с
    /// воскрешением
    /// </summary>
    [Serializable, Preserve]
    public sealed class AnyAllyOrSelfTarget : TargetKind
    {
        /// <summary>Описание вида</summary>
        public override string Description => "Союзник или сам герой, живой или павший, по выбору игрока.";

        /// <summary>Выбирает игрок</summary>
        public override TargetChoice Choice => TargetChoice.Player;

        /// <summary>Вся своя сторона</summary>
        public override TargetZones Zones => TargetZones.Hero | TargetZones.OtherAllies;

        /// <summary>Живые и павшие</summary>
        public override bool AllowsDead => true;

        /// <summary>Все пешки своей стороны вместе с героем и павшими</summary>
        /// <param name="query">Герой и стороны боя</param>
        protected internal override IReadOnlyList<ExamplePawn> GetAllowed(in TargetQuery query) => query.OwnSide;

        /// <summary>Выбранные игроком из допустимых</summary>
        /// <param name="query">Герой и стороны боя</param>
        /// <param name="selected">Выбор игрока</param>
        protected internal override IReadOnlyList<ExamplePawn> Resolve(in TargetQuery query,
            IReadOnlyList<ExamplePawn> selected) =>
            TargetsController.GetChosen(GetAllowed(query), selected);
    }
}
