using System;
using System.Collections.Generic;
using Vortex.Core.ImpactWaveSystem.Abstractions;

namespace Vortex.Core.ImpactWaveSystem.Model.Runtime
{
    /// <summary>
    /// Одна цепочка от внешнего запроса до выдачи лога: вход, участники корня, счётчик кадров, записи кадров,
    /// обработчики итога.
    /// </summary>
    /// <remarks>
    /// Превью это или нет, у корня не записано: корень не переживает смены признака превью, поэтому вид всех
    /// существующих корней — это сам признак.
    /// </remarks>
    internal sealed class ImpactRoot
    {
        /// <summary>Источник корневого кадра.</summary>
        internal IImpactSource Source { get; }

        /// <summary>Капсула источника на момент вызова — с ней исполнится корневой кадр.</summary>
        internal IImpactCapsule Capsule { get; }

        /// <summary>Цели корневого кадра — копия на момент запуска.</summary>
        internal IReadOnlyList<IImpactParticipant> Targets { get; }

        /// <summary>Метаданные корневого кадра.</summary>
        internal object Metadata { get; }

        /// <summary>
        /// Уникальные участники корня: источник первым, затем цели по порядку. Они же — участники корневого кадра; после
        /// создания корня состав не меняется.
        /// </summary>
        internal List<IImpactParticipant> Participants { get; }

        /// <summary>Записи закрытых кадров по порядку.</summary>
        internal List<ImpactFrameRecord> Records { get; } = new List<ImpactFrameRecord>();

        /// <summary>Обработчик вызвавшего: лог корня со статусом.</summary>
        internal Action<ImpactRootLog> OnLog { get; }

        /// <summary>
        /// Обработчик вызвавшего: исключение, из-за которого лога не будет. <c>null</c> — корень синхронного вызова, его
        /// исключение пробрасывается.
        /// </summary>
        internal Action<Exception> OnFailed { get; }

        /// <summary>Число открытых кадров корня.</summary>
        internal int FrameCount { get; set; }

        internal ImpactRoot(IImpactSource source, IImpactCapsule capsule, IReadOnlyList<IImpactParticipant> targets,
            List<IImpactParticipant> participants, object metadata, Action<ImpactRootLog> onLog,
            Action<Exception> onFailed)
        {
            Source = source;
            Capsule = capsule;
            Targets = targets;
            Participants = participants;
            Metadata = metadata;
            OnLog = onLog;
            OnFailed = onFailed;
        }
    }
}
