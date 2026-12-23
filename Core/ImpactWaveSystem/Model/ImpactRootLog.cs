using System.Collections.Generic;
using Vortex.Core.ImpactWaveSystem.Model.Enums;

namespace Vortex.Core.ImpactWaveSystem.Model
{
    /// <summary>
    /// Итог корня, выданный вызывающему: статус и записи закрытых кадров по порядку. После выдачи не меняется.
    /// </summary>
    public sealed class ImpactRootLog
    {
        /// <summary>Статус корня.</summary>
        public RootStatus Status { get; }

        /// <summary>Записи закрытых кадров по порядку.</summary>
        public IReadOnlyList<ImpactFrameRecord> Frames { get; }

        internal ImpactRootLog(RootStatus status, ImpactFrameRecord[] frames)
        {
            Status = status;
            Frames = frames;
        }
    }
}
