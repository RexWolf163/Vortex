using System.Collections.Generic;
using Vortex.Core.ImpactWaveSystem.Abstractions;

namespace Vortex.Core.ImpactWaveSystem.Model
{
    /// <summary>Просьба реакции о новом кадре: источник, цели, метаданные.</summary>
    public readonly struct ImpactRequest
    {
        /// <summary>Источник нового кадра.</summary>
        public IImpactSource Source { get; }

        /// <summary>Цели нового кадра.</summary>
        public IReadOnlyList<IImpactParticipant> Targets { get; }

        /// <summary>Метаданные, непрозрачные для оркестратора.</summary>
        public object Metadata { get; }

        /// <summary>Создаёт запрос.</summary>
        /// <param name="source">Источник нового кадра.</param>
        /// <param name="targets">Цели нового кадра.</param>
        /// <param name="metadata">Метаданные.</param>
        public ImpactRequest(IImpactSource source, IReadOnlyList<IImpactParticipant> targets, object metadata)
        {
            Source = source;
            Targets = targets;
            Metadata = metadata;
        }
    }
}
