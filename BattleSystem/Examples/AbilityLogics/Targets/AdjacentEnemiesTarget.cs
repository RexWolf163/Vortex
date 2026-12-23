using System;
using System.Collections.Generic;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.AbilityLogics.Controllers;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Pawn.Controllers;
using Vortex.BattleSystem.Examples.Pawn.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Targets
{
    /// <summary>
    /// Вид цели «соседи врага»: живые противники, стоящие в строю вплотную к выбранному, сверху и снизу. Павший и
    /// изгнанный место в строю сохраняют: дальше них соседей не ищут.
    /// </summary>
    /// <remarks>Стоит только вместе с видом «враг»: без выбранного врага соседей нет.</remarks>
    [Serializable, Preserve]
    public sealed class AdjacentEnemiesTarget : TargetKind
    {
        /// <summary>Описание вида</summary>
        public override string Description => "Живые враги вплотную к выбранному; через павшего удар не идёт.";

        /// <summary>Состав следует из выбранного врага</summary>
        public override TargetChoice Choice => TargetChoice.Automatic;

        /// <summary>Враги, кроме выбранного</summary>
        public override TargetZones Zones => TargetZones.OtherEnemies;

        /// <summary>Только живые</summary>
        public override bool AllowsDead => false;

        /// <summary>Живые противники, у которых есть живой сосед: выбрав его, игрок заденет их</summary>
        /// <param name="query">Герой и стороны боя</param>
        protected internal override IReadOnlyList<ExamplePawn> GetAllowed(in TargetQuery query) =>
            FindNeighbours(query, TargetsController.GetLiving(query.Enemies));

        /// <summary>Живые соседи выбранного врага</summary>
        /// <param name="query">Герой и стороны боя</param>
        /// <param name="selected">Выбор игрока; враг в нём не больше чем один</param>
        protected internal override IReadOnlyList<ExamplePawn> Resolve(in TargetQuery query,
            IReadOnlyList<ExamplePawn> selected) => FindNeighbours(query, selected);

        /// <summary>Живые противники, стоящие вплотную к кому-то из этих пешек</summary>
        private static List<ExamplePawn> FindNeighbours(in TargetQuery query, IReadOnlyList<ExamplePawn> among)
        {
            var neighbours = new List<ExamplePawn>();
            for (var i = 0; i < query.Enemies.Count; i++)
                if (!query.Enemies[i].IsDead() && HasNeighbour(query, i, among))
                    neighbours.Add(query.Enemies[i]);
            return neighbours;
        }

        /// <summary>Среди пешек есть стоящая вплотную к противнику с этим номером</summary>
        private static bool HasNeighbour(in TargetQuery query, int index, IReadOnlyList<ExamplePawn> among) =>
            IsAdjacent(query, index, index - 1, among) || IsAdjacent(query, index, index + 1, among);

        private static bool IsAdjacent(in TargetQuery query, int index, int other, IReadOnlyList<ExamplePawn> among) =>
            other >= 0 && other < query.Enemies.Count &&
            Math.Abs(query.EnemyPlaces[index] - query.EnemyPlaces[other]) == 1 &&
            TargetsController.Contains(among, query.Enemies[other]);
    }
}
