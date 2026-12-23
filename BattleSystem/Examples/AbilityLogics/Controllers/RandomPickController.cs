using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.Battle.Bus;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Controllers
{
    /// <summary>
    /// Случайный выбор из списка: номер варианта броском боя и выбор нескольких разных. Что выбирают, не знает.
    /// </summary>
    internal static class RandomPickController
    {
        /// <summary>
        /// Взять несколько разных: каждый взятый убирается из вариантов. Вариантов не больше, чем нужно, — все, номер не
        /// спрашивается
        /// </summary>
        /// <param name="candidates">Варианты; список не меняется</param>
        /// <param name="count">Сколько взять, не меньше 1</param>
        /// <param name="pick">Номер с 0 среди стольких вариантов, сколько осталось</param>
        /// <returns>Новый список: порядок — порядок выбора, а когда берутся все — порядок вариантов</returns>
        /// <exception cref="ArgumentOutOfRangeException">Взять нужно меньше 1</exception>
        internal static List<T> PickDistinct<T>(IReadOnlyList<T> candidates, int count, Func<int, int> pick)
        {
            if (count < 1)
                throw new ArgumentOutOfRangeException(nameof(count), count, "Случайный выбор: взять нужно не меньше 1.");

            var rest = new List<T>(candidates);
            if (rest.Count <= count)
                return rest;

            var picked = new List<T>(count);
            while (picked.Count < count)
            {
                var index = pick(rest.Count);
                picked.Add(rest[index]);
                rest.RemoveAt(index);
            }

            return picked;
        }

        /// <summary>
        /// Номер варианта с 0 — бросок одной кости боя с числом граней по числу вариантов. Только в бою: в пробе бросок
        /// запрещён
        /// </summary>
        /// <param name="options">Число вариантов, от 1 до 255</param>
        /// <exception cref="InvalidOperationException">Логика броска ответила не номером грани</exception>
        /// <exception cref="OverflowException">Вариантов больше 255</exception>
        internal static int RollPick(int options)
        {
            var roll = BattleBus.Roll(checked((byte)options));
            return roll >= 1 && roll <= options
                ? roll - 1
                : throw new InvalidOperationException(
                    $"Случайный выбор: логика броска боя ответила {roll} на кость в {options} граней.");
        }
    }
}
