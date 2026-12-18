using System.Collections.Generic;
using Vortex.Core.Extensions.LogicExtensions.SerializationSystem;

namespace Vortex.BattleSystem.BuffSystemV2.Model
{
    /// <summary>
    /// Набор экземпляров баффов носителя в порядке наложения. Только состояние: операции состава и решения стэкинга —
    /// итерация 5, исполнение наложения и снятия — итерация 8. Сохраняется.
    /// </summary>
    [POCO]
    public sealed class BuffSet
    {
        /// <summary>Пустой набор</summary>
        public BuffSet()
        {
        }

        /// <summary>Экземпляры в порядке наложения. Сохраняется.</summary>
        [IsPOCO]
        internal List<BuffInstance> Items { get; set; } = new();

        /// <summary>Число экземпляров</summary>
        public int Count => Items.Count;

        /// <summary>Экземпляр по порядковому номеру наложения</summary>
        /// <param name="index">Номер от 0</param>
        public BuffInstance Get(int index) => Items[index];
    }
}
