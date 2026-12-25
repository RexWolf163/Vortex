using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Controllers
{
    /// <summary>
    /// Выбор игрока: виды цели одной стороны, которые он выбирает, складываются в один выбор — указывают одну пешку, и она
    /// достаётся каждому виду, которому подходит. Виды разных сторон — разные выборы.
    /// </summary>
    internal static partial class TargetsController
    {
        private const TargetZones OwnSide = TargetZones.Hero | TargetZones.OtherAllies;
        private const TargetZones EnemySide = TargetZones.MainEnemy | TargetZones.OtherEnemies;

        /// <summary>Сложить строки видов, которые выбирает игрок, по сторонам</summary>
        /// <param name="targets">Цели по видам; строка есть у каждого вида на выбор игрока</param>
        /// <param name="kinds">Все виды цели способности без повторов</param>
        /// <returns>По выбору на сторону, в порядке видов; игрок никого не выбирает — пусто</returns>
        /// <exception cref="InvalidOperationException">Строки вида нет</exception>
        internal static List<TargetSelection> GetSelections(TargetsByKind targets, IReadOnlyList<TargetKind> kinds)
        {
            var sides = new List<(TargetZones Side, List<Type> Kinds, List<ExamplePawn> Pawns)>();
            foreach (var kind in kinds)
            {
                if (kind.Choice != TargetChoice.Player)
                    continue;
                var side = GetSide(kind);
                var index = sides.FindIndex(known => known.Side == side);
                if (index < 0)
                {
                    index = sides.Count;
                    sides.Add((side, new List<Type>(), new List<ExamplePawn>()));
                }

                sides[index].Kinds.Add(kind.GetType());
                AddMissing(sides[index].Pawns, GetPawns(targets, kind.GetType()));
            }

            return sides.ConvertAll(side => new TargetSelection(side.Kinds, side.Pawns));
        }

        /// <summary>Вид задевает обе стороны: к какому выбору его отнести, не понять</summary>
        /// <param name="kind">Вид цели</param>
        internal static bool IsBothSides(TargetKind kind) =>
            (kind.Zones & OwnSide) != TargetZones.None && (kind.Zones & EnemySide) != TargetZones.None;

        /// <summary>
        /// Пешка всё ещё подходит виду, за который её выбрали при запуске. Пока запуск ждал очереди, живая могла пасть:
        /// другому виду того же выбора она, может быть, и подойдёт, но выбирали её не для него
        /// </summary>
        /// <param name="pawn">Выбранная пешка</param>
        /// <param name="kinds">Все виды цели способности без повторов</param>
        /// <param name="resolved">Цели, определённые при запуске</param>
        /// <param name="allowed">Допустимые цели видов сейчас</param>
        internal static bool IsStillAllowed(ExamplePawn pawn, IReadOnlyList<TargetKind> kinds, TargetsByKind resolved,
            TargetsByKind allowed)
        {
            foreach (var kind in kinds)
                if (kind.Choice == TargetChoice.Player && Contains(GetPawns(resolved, kind.GetType()), pawn) &&
                    Contains(GetPawns(allowed, kind.GetType()), pawn))
                    return true;
            return false;
        }

        private static IEnumerable<string> GetNames(IReadOnlyList<Type> kinds)
        {
            foreach (var kind in kinds)
                yield return kind.Name;
        }

        private static TargetZones GetSide(TargetKind kind) =>
            (kind.Zones & OwnSide) != TargetZones.None ? OwnSide : EnemySide;
    }
}
