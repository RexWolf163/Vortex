using System.Collections.Generic;
using Vortex.Core.ImpactWaveSystem.Abstractions;

namespace Vortex.Core.ImpactWaveSystem.Model.Runtime
{
    /// <summary>
    /// Одна неделимая порция воздействия: вход, место в цепочке, участники кадра и собранные запросы.
    /// Автор кадра — подпись последнего звена цепочки.
    /// </summary>
    internal sealed class ImpactFrame
    {
        /// <summary>Источник кадра.</summary>
        internal IImpactSource Source { get; }

        /// <summary>Капсула источника, запомненная при приёме корня или запроса.</summary>
        internal IImpactCapsule Capsule { get; }

        /// <summary>Цели кадра — копия, как переданы; повторы допустимы.</summary>
        internal IReadOnlyList<IImpactParticipant> Targets { get; }

        /// <summary>Метаданные кадра.</summary>
        internal object Metadata { get; }

        /// <summary>Цепочка подписей инициаторов от корня.</summary>
        internal ImpactChain Chain { get; }

        /// <summary>Глубина — длина цепочки: 0 у корневого кадра.</summary>
        internal int Depth => Chain.Length;

        /// <summary>
        /// Уникальные участники кадра: источник первым, затем цели по порядку. У корневого кадра — список корня, поэтому
        /// состав не меняется.
        /// </summary>
        internal List<IImpactParticipant> Participants { get; }

        /// <summary>Запросы на новые кадры, принятые сборщиком.</summary>
        internal List<ImpactPendingRequest> Requests { get; } = new List<ImpactPendingRequest>();

        internal ImpactFrame(IImpactSource source, IImpactCapsule capsule, IReadOnlyList<IImpactParticipant> targets,
            List<IImpactParticipant> participants, object metadata, ImpactChain chain)
        {
            Source = source;
            Capsule = capsule;
            Targets = targets;
            Participants = participants;
            Metadata = metadata;
            Chain = chain;
        }
    }
}
