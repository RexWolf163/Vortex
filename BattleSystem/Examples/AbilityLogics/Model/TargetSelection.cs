using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Vortex.BattleSystem.Examples.Pawn.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Model
{
    /// <summary>
    /// Один выбор игрока или ИИ: из этих пешек указывают ровно одну. Виды цели одной стороны, которые выбирают, сложены
    /// вместе: выбранная пешка достаётся каждому виду, которому она подходит, остальные остаются без цели.
    /// </summary>
    public sealed class TargetSelection
    {
        /// <summary>Выбор; списки копируются</summary>
        /// <param name="kinds">Точные типы видов цели, хотя бы один</param>
        /// <param name="pawns">Пешки, подходящие хоть одному из видов; пустой список — выбирать некого</param>
        /// <exception cref="ArgumentNullException">Нет списка</exception>
        /// <exception cref="ArgumentException">Нет ни одного вида; пустой элемент или повтор пешки</exception>
        internal TargetSelection(IReadOnlyList<Type> kinds, IReadOnlyList<ExamplePawn> pawns)
        {
            if (kinds == null)
                throw new ArgumentNullException(nameof(kinds));
            if (kinds.Count == 0)
                throw new ArgumentException("Выбор цели: нет ни одного вида.", nameof(kinds));
            Kinds = new ReadOnlyCollection<Type>(new List<Type>(kinds));
            Pawns = PawnListCopy.Create(pawns, nameof(pawns));
        }

        /// <summary>Точные типы видов цели, сложенных в этот выбор</summary>
        public IReadOnlyList<Type> Kinds { get; }

        /// <summary>Кого можно указать, без повторов; может быть пустым</summary>
        public IReadOnlyList<ExamplePawn> Pawns { get; }
    }
}
