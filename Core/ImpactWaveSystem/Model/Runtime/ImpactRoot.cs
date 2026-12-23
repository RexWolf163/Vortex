using System;
using System.Collections.Generic;
using System.Threading;
using Vortex.Core.ImpactWaveSystem.Abstractions;
using Vortex.Core.ImpactWaveSystem.Model.Enums;

namespace Vortex.Core.ImpactWaveSystem.Model.Runtime
{
    /// <summary>
    /// Одна цепочка от внешнего запроса до выдачи лога: вход, токен прерывания, участники корня, счётчик кадров,
    /// записи кадров, обработчики итога, место в очереди и регистрация отмены.
    /// </summary>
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
        /// Токен внешнего прерывания; проверяется в очереди, на старте корня и на границе кадров асинхронного разбора. У
        /// синхронного вызова токена нет.
        /// </summary>
        internal CancellationToken Token { get; }

        /// <summary>Вид расчёта — один на все кадры корня.</summary>
        internal CalculationKind Kind { get; }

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

        /// <summary>Узел корня в очереди ожидающих; <c>null</c>, если корень не в очереди.</summary>
        internal LinkedListNode<ImpactRoot> QueueNode { get; set; }

        /// <summary>Регистрация отмены по токену; освобождается при старте корня и при выдаче лога.</summary>
        internal CancellationTokenRegistration CancelRegistration { get; set; }

        internal ImpactRoot(IImpactSource source, IImpactCapsule capsule, IReadOnlyList<IImpactParticipant> targets,
            List<IImpactParticipant> participants, object metadata, Action<ImpactRootLog> onLog,
            Action<Exception> onFailed, CancellationToken token, CalculationKind kind)
        {
            Source = source;
            Capsule = capsule;
            Targets = targets;
            Participants = participants;
            Metadata = metadata;
            OnLog = onLog;
            OnFailed = onFailed;
            Token = token;
            Kind = kind;
        }
    }
}
