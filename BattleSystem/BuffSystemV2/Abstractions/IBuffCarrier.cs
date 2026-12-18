using System.Collections.Generic;
using Vortex.BattleSystem.BuffSystemV2.Model;
using Vortex.BattleSystem.CoreV2.Model;

namespace Vortex.BattleSystem.BuffSystemV2.Abstractions
{
    /// <summary>
    /// Что баффы требуют от модели носителя (бойца): набор баффов и свои поля параметров. Правил здесь нет.
    /// </summary>
    public interface IBuffCarrier
    {
        /// <summary>Набор баффов носителя</summary>
        BuffSet Buffs { get; }

        /// <summary>
        /// Добавить свои поля параметров в буфер; очищает буфер вызывающий
        /// </summary>
        /// <param name="buffer">Буфер вызывающего</param>
        void CollectFields(List<ParameterField> buffer);
    }
}
