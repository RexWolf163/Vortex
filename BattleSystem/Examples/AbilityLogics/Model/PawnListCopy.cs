using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Vortex.BattleSystem.Examples.Pawn.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Model
{
    /// <summary>Копия списка пешек для неизменяемых данных пакета</summary>
    internal static class PawnListCopy
    {
        /// <summary>Скопировать список в вид только для чтения</summary>
        /// <param name="pawns">Пешки; список может быть пустым</param>
        /// <param name="name">Имя параметра — для текста отказа</param>
        /// <exception cref="ArgumentNullException">Нет списка</exception>
        /// <exception cref="ArgumentException">Пустой элемент или повтор пешки</exception>
        internal static IReadOnlyList<ExamplePawn> Create(IReadOnlyList<ExamplePawn> pawns, string name)
        {
            if (pawns == null)
                throw new ArgumentNullException(name);
            var copy = new List<ExamplePawn>(pawns.Count);
            foreach (var pawn in pawns)
            {
                if (pawn == null)
                    throw new ArgumentException("Список пешек: пустой элемент.", name);
                if (copy.Contains(pawn))
                    throw new ArgumentException($"Список пешек: {pawn} повторяется.", name);
                copy.Add(pawn);
            }

            return new ReadOnlyCollection<ExamplePawn>(copy);
        }
    }
}
