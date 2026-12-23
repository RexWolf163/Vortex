using System.Collections.Generic;
using Vortex.Core.ImpactWaveSystem.Abstractions;

namespace Vortex.Core.ImpactWaveSystem.Model
{
    /// <summary>
    /// След одного закрытого кадра: глубина, автор, вход кадра, изменённые поля и подписи авторов запросов,
    /// отброшенных по цепочке.
    /// </summary>
    public sealed class ImpactFrameRecord
    {
        /// <summary>Глубина кадра: 0 у корневого.</summary>
        public int Depth { get; }

        /// <summary>Подпись инициатора кадра; у корневого — <c>null</c>.</summary>
        public object Author { get; }

        /// <summary>Источник кадра.</summary>
        public IImpactSource Source { get; }

        /// <summary>Цели кадра, как переданы.</summary>
        public IReadOnlyList<IImpactParticipant> Targets { get; }

        /// <summary>Метаданные кадра.</summary>
        public object Metadata { get; }

        /// <summary>Изменения полей: поля, в накопитель которых за кадр была хотя бы одна запись.</summary>
        public IReadOnlyList<ImpactFieldChange> Changes { get; }

        /// <summary>Подписи авторов запросов, отброшенных потому, что автор уже есть в цепочке ветки.</summary>
        public IReadOnlyList<object> DroppedAuthors { get; }

        internal ImpactFrameRecord(int depth, object author, IImpactSource source, IImpactParticipant[] targets,
            object metadata, ImpactFieldChange[] changes, object[] droppedAuthors)
        {
            Depth = depth;
            Author = author;
            Source = source;
            Targets = targets;
            Metadata = metadata;
            Changes = changes;
            DroppedAuthors = droppedAuthors;
        }
    }
}
