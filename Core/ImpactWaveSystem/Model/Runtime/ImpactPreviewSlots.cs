using System.Collections.Generic;

namespace Vortex.Core.ImpactWaveSystem.Model.Runtime
{
    /// <summary>
    /// Чьи слоты превью заняты: поля и счётчики, которые превью меняло. Только данные — пишет и опустошает их
    /// <c>ImpactPreviewSlotController</c>.
    /// </summary>
    /// <remarks>
    /// Нужны только для снятия слотов. Занят ли слот, отвечает отметка на самом поле или счётчике, поэтому поиска по
    /// спискам нет.
    /// </remarks>
    internal static class ImpactPreviewSlots
    {
        /// <summary>Поля с занятым слотом, каждое один раз.</summary>
        internal static readonly List<ImpactField> Fields = new List<ImpactField>();

        /// <summary>Счётчики с занятым слотом, каждый один раз.</summary>
        internal static readonly List<ImpactCounter> Counters = new List<ImpactCounter>();
    }
}
