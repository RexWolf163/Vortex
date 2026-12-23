using System;
using System.Collections.Generic;
using Vortex.BattleSystem.ImpactRules.Model;

namespace Vortex.BattleSystem.Traits.Model
{
    /// <summary>
    /// Правило пакета для списков пешек во входах и ответах (цели и кандидаты): список задан, пустых элементов нет;
    /// хранится копия только для чтения.
    /// </summary>
    internal static class PawnLists
    {
        /// <summary>Копия списка пешек только для чтения; пустой список или пустой элемент — исключение</summary>
        /// <param name="list">Список</param>
        /// <param name="paramName">Имя параметра для исключения</param>
        /// <param name="emptyItemMessage">Текст исключения о пустом элементе</param>
        /// <exception cref="ArgumentNullException">Нет списка</exception>
        /// <exception cref="ArgumentException">Пустой элемент</exception>
        internal static IReadOnlyList<BasePawn> CopyNonNull(IReadOnlyList<BasePawn> list, string paramName,
            string emptyItemMessage)
        {
            if (list == null)
                throw new ArgumentNullException(paramName);

            var copy = new BasePawn[list.Count];
            for (var i = 0; i < copy.Length; i++)
                copy[i] = list[i] ?? throw new ArgumentException(emptyItemMessage, paramName);
            return Array.AsReadOnly(copy);
        }
    }
}
