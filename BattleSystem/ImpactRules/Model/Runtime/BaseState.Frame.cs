using System;
using UnityEngine;
using Vortex.Core.ImpactWaveSystem.Abstractions;

namespace Vortex.BattleSystem.ImpactRules.Model.Runtime
{
    /// <summary>
    /// Кадр, в чьей логике идёт вызов: метаданные кадра, подпись реакции и сборщик её запросов (у капсулы — без подписи
    /// и сборщика). Из него команды пешки и постановка дочернего кадра берут причину. Ставят только капсула пешки,
    /// обёртка реакции и вызов валидатора — областью <see cref="EnterFrame"/> на время вызова логики; выход из области
    /// возвращает прежний кадр. Вне логик — null: корень свежий. Кадр видят и синхронные обработчики, вызванные под
    /// логикой (подписчики приёмника фактов): их команды продолжают цепочку подписей кадра. Только главный поток;
    /// логики синхронны — после возврата из логики кадра нет.
    /// </summary>
    internal static partial class BaseState
    {
        /// <summary>Текущий кадр; null — вызов не из логики</summary>
        internal static CurrentFrame? Frame { get; private set; }

        /// <summary>Поставить кадр на время вызова логики; выход из области возвращает прежний</summary>
        /// <param name="frame">Кадр логики</param>
        internal static FrameScope EnterFrame(in CurrentFrame frame)
        {
            var previous = Frame;
            Frame = frame;
            return new FrameScope(previous);
        }

        /// <summary>Метаданные — текущего кадра: вызов идёт из логики именно этого кадра</summary>
        /// <param name="metadata">Метаданные</param>
        internal static bool IsCurrentFrame(CallMetadata metadata) =>
            Frame is { } frame && ReferenceEquals(frame.Metadata, metadata);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetFrameOnSessionStart() => Frame = null;

        /// <summary>Область кадра: при выходе возвращает прежний кадр</summary>
        internal readonly struct FrameScope : IDisposable
        {
            private readonly CurrentFrame? _previous;

            internal FrameScope(CurrentFrame? previous) => _previous = previous;

            public void Dispose() => Frame = _previous;
        }
    }

    /// <summary>Кадр логики: метаданные, автор записей журнала, подпись реакции и сборщик её запросов</summary>
    internal readonly struct CurrentFrame
    {
        internal CurrentFrame(CallMetadata metadata, Signature author, Signature? reactionSignature,
            IImpactRequestCollector requests)
        {
            Metadata = metadata;
            Author = author;
            ReactionSignature = reactionSignature;
            Requests = requests;
        }

        /// <summary>Метаданные кадра</summary>
        internal CallMetadata Metadata { get; }

        /// <summary>
        /// Автор записей журнала из этого вызова: у капсулы — исполнитель и вид кадра, у реакции — подпись реакции
        /// </summary>
        internal Signature Author { get; }

        /// <summary>Подпись реакции; null — фаза капсул</summary>
        internal Signature? ReactionSignature { get; }

        /// <summary>Сборщик запросов этого вызова реакции; null — фаза капсул</summary>
        internal IImpactRequestCollector Requests { get; }
    }
}
