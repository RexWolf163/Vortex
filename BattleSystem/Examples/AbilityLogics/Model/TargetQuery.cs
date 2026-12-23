using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Vortex.BattleSystem.Examples.Pawn.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Model
{
    /// <summary>
    /// Вход вида цели: герой и обе стороны боя. Стороны — в порядке индекса боя, вместе с павшими, без изгнанных. Рядом с
    /// противниками — их места в строю: место изгнанного остаётся пустым, поэтому соседние в списке пешки не всегда
    /// стоят вплотную.
    /// </summary>
    public readonly struct TargetQuery
    {
        /// <summary>Собрать вход</summary>
        /// <param name="hero">Пешка-владелец способности</param>
        /// <param name="ownSide">Своя сторона вместе с героем</param>
        /// <param name="enemies">Сторона противника</param>
        /// <param name="enemyPlaces">Места противников в строю, по одному на пешку, по возрастанию</param>
        /// <exception cref="ArgumentNullException">Нет героя, списка стороны или мест</exception>
        /// <exception cref="ArgumentException">
        /// Пустой элемент или повтор в списке стороны; мест не столько, сколько противников, или они не по возрастанию
        /// </exception>
        internal TargetQuery(ExamplePawn hero, IReadOnlyList<ExamplePawn> ownSide, IReadOnlyList<ExamplePawn> enemies,
            IReadOnlyList<int> enemyPlaces)
        {
            Hero = hero ?? throw new ArgumentNullException(nameof(hero));
            OwnSide = PawnListCopy.Create(ownSide, nameof(ownSide));
            Enemies = PawnListCopy.Create(enemies, nameof(enemies));
            EnemyPlaces = CopyPlaces(enemyPlaces, Enemies.Count);
        }

        /// <summary>Пешка-владелец способности</summary>
        public ExamplePawn Hero { get; }

        /// <summary>Своя сторона вместе с героем, в порядке индекса боя</summary>
        public IReadOnlyList<ExamplePawn> OwnSide { get; }

        /// <summary>Сторона противника, в порядке индекса боя</summary>
        public IReadOnlyList<ExamplePawn> Enemies { get; }

        /// <summary>
        /// Места противников в строю: место с номером i — у пешки <see cref="Enemies"/>[i]. Вплотную стоят пешки, чьи
        /// места различаются на 1
        /// </summary>
        public IReadOnlyList<int> EnemyPlaces { get; }

        private static IReadOnlyList<int> CopyPlaces(IReadOnlyList<int> places, int count)
        {
            if (places == null)
                throw new ArgumentNullException(nameof(places));
            if (places.Count != count)
                throw new ArgumentException($"Места противников: {places.Count} на {count} пешек.", nameof(places));
            var copy = new List<int>(count);
            foreach (var place in places)
            {
                if (copy.Count > 0 && place <= copy[copy.Count - 1])
                    throw new ArgumentException("Места противников стоят не по возрастанию.", nameof(places));
                copy.Add(place);
            }

            return new ReadOnlyCollection<int>(copy);
        }
    }
}
