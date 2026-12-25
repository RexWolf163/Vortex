using System.Collections.Generic;
using Vortex.BattleSystem.Examples.Pawn.Controllers;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.ImpactRules.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Controllers
{
    /// <summary>
    /// Общие отборы пешек: живые, павшие, выбранные из допустимых, объединение без повторов. Только из аргументов, порядок
    /// списка сохраняется.
    /// </summary>
    internal static partial class TargetsController
    {
        /// <summary>Живые пешки списка</summary>
        /// <param name="pawns">Пешки</param>
        /// <param name="except">Кого пропустить; null — никого</param>
        internal static List<ExamplePawn> GetLiving(IReadOnlyList<ExamplePawn> pawns, ExamplePawn except = null)
        {
            var living = new List<ExamplePawn>(pawns.Count);
            foreach (var pawn in pawns)
                if (!ReferenceEquals(pawn, except) && !pawn.IsDead())
                    living.Add(pawn);
            return living;
        }

        /// <summary>Павшие пешки списка</summary>
        /// <param name="pawns">Пешки</param>
        /// <param name="except">Кого пропустить</param>
        internal static List<ExamplePawn> GetFallen(IReadOnlyList<ExamplePawn> pawns, ExamplePawn except)
        {
            var fallen = new List<ExamplePawn>();
            foreach (var pawn in pawns)
                if (!ReferenceEquals(pawn, except) && pawn.IsDead())
                    fallen.Add(pawn);
            return fallen;
        }

        /// <summary>Дописать в список пешек, которых в нём ещё нет</summary>
        /// <param name="pawns">Список — дописывается в конец</param>
        /// <param name="added">Кого дописать</param>
        internal static void AddMissing(List<ExamplePawn> pawns, IReadOnlyList<ExamplePawn> added)
        {
            foreach (var pawn in added)
                if (!Contains(pawns, pawn))
                    pawns.Add(pawn);
        }

        /// <summary>Допустимые пешки, которые есть среди выбранных или предложенных</summary>
        /// <param name="allowed">Допустимые виду</param>
        /// <param name="selected">Выбор игрока по всем видам способности или кандидаты в цели</param>
        internal static List<ExamplePawn> GetChosen(IReadOnlyList<ExamplePawn> allowed,
            IReadOnlyList<BasePawn> selected)
        {
            var chosen = new List<ExamplePawn>();
            foreach (var pawn in allowed)
                if (Contains(selected, pawn))
                    chosen.Add(pawn);
            return chosen;
        }

        /// <summary>Пешка есть в списке; сравнение по ссылке</summary>
        /// <param name="pawns">Пешки</param>
        /// <param name="wanted">Искомая пешка</param>
        internal static bool Contains(IReadOnlyList<BasePawn> pawns, BasePawn wanted)
        {
            foreach (var pawn in pawns)
                if (ReferenceEquals(pawn, wanted))
                    return true;
            return false;
        }
    }
}
