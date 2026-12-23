using System;
using System.Collections.Generic;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.AbilityLogics.Controllers;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Targets
{
    /// <summary>Вид цели «враг»: один живой противник, которого выбирает игрок</summary>
    [Serializable, Preserve]
    public sealed class EnemyTarget : TargetKind
    {
        /// <summary>Описание вида</summary>
        public override string Description => "Живой враг по выбору игрока.";

        /// <summary>Выбирает игрок</summary>
        public override TargetChoice Choice => TargetChoice.Player;

        /// <summary>Выбранный враг</summary>
        public override TargetZones Zones => TargetZones.MainEnemy;

        /// <summary>Только живые</summary>
        public override bool AllowsDead => false;

        /// <summary>Все живые противники</summary>
        /// <param name="query">Герой и стороны боя</param>
        protected internal override IReadOnlyList<ExamplePawn> GetAllowed(in TargetQuery query) =>
            TargetsController.GetLiving(query.Enemies);

        /// <summary>Выбранные игроком из допустимых</summary>
        /// <param name="query">Герой и стороны боя</param>
        /// <param name="selected">Выбор игрока</param>
        protected internal override IReadOnlyList<ExamplePawn> Resolve(in TargetQuery query,
            IReadOnlyList<ExamplePawn> selected) =>
            TargetsController.GetChosen(GetAllowed(query), selected);
    }
}
