using System.Collections.Generic;
using Vortex.Core.ImpactWaveSystem.Abstractions;
using Vortex.Core.ImpactWaveSystem.Config;
using Vortex.Core.ImpactWaveSystem.Model;
using Vortex.Core.ImpactWaveSystem.Model.Enums;
using Vortex.Core.ImpactWaveSystem.Model.Runtime;

namespace Vortex.Core.ImpactWaveSystem.Controllers
{
    /// <summary>
    /// Расчёт корня по кадрам: старт корня и шаг кадра — капсулы, реакции по приоритету, закрытие, фильтр запросов по
    /// цепочке, лимиты, дочерние кадры в глубину. Когда и какой корень считать, решает контроллер расчёта; шаги для
    /// асинхронного и синхронного разбора одни. Единственный, кто пишет во время расчёта фазу кадра и отметку «идёт шаг
    /// кадра».
    /// </summary>
    /// <remarks>
    /// Шаг возвращает <see cref="RootStatus.None"/>, если корень не прерван; цепочка закончена, когда стек пуст. Лимиты сравниваются «больше значения»
    /// и применяются буквально, без особого случая для значения ≤ 0. Исключение капсулы или реакции не перехватывается,
    /// фаза не восстанавливается.
    /// </remarks>
    internal static class ImpactFrameController
    {
        /// <summary>Старт корня: корневой кадр в стек. Накопители участников проверяет шаг кадра.</summary>
        internal static void StartRoot(ImpactRoot root, Stack<ImpactFrame> frames)
        {
            root.FrameCount = 0;
            frames.Push(new ImpactFrame(root.Source, root.Capsule, root.Targets, root.Participants, root.Metadata,
                ImpactChain.Empty));
        }

        /// <summary>
        /// Шаг кадра со стека. <see cref="RootStatus.None"/> — корень не прерван: следующий кадр — на вершине стека, пустой
        /// стек — цепочка разрешена до конца. Иначе — итог прерванного корня. На весь шаг, вместе с подготовкой и закрытием
        /// кадра, поднята отметка «идёт шаг кадра»; она снимается и при исключении.
        /// </summary>
        internal static RootStatus StepFrame(ImpactRoot root, Stack<ImpactFrame> frames)
        {
            ImpactWaveState.IsFrameStep = true;
            try
            {
                return ComputeFrame(root, frames);
            }
            finally
            {
                ImpactWaveState.IsFrameStep = false;
            }
        }

        /// <summary>Расчёт кадра со стека: от проверки лимита кадров до дочерних кадров в стеке.</summary>
        private static RootStatus ComputeFrame(ImpactRoot root, Stack<ImpactFrame> frames)
        {
            var frame = frames.Pop();
            var limits = ImpactWaveState.Limits;
            root.FrameCount++;
            if (IsExceeded(limits.FramesPerRoot, root.FrameCount))
                return Exceed("frames per root", limits.FramesPerRoot, root);

            foreach (var participant in frame.Participants)
            foreach (var field in participant.Fields)
            {
                field.CheckAndClearAccumulator();
                field.ClearEdits();
            }

            ImpactWaveState.Phase = FramePhase.Capsules;
            foreach (var target in frame.Targets)
                frame.Capsule.Apply(target, frame.Metadata);

            ImpactWaveState.Phase = FramePhase.Reactions;
            var reactions = CollectReactions(frame);
            IReadOnlyList<object> targets = frame.Targets;
            foreach (var entry in reactions)
            {
                var collector = new ImpactRequestCollector(root.Participants, frame, entry.Signature);
                entry.Reaction.Invoke(frame.Source, targets, frame.Metadata, collector);
                collector.Close();
            }

            ImpactWaveState.Phase = FramePhase.OutsideFrame;
            var changes = new List<ImpactFieldChange>();
            foreach (var participant in frame.Participants)
            foreach (var field in participant.Fields)
            {
                var before = field.CommitAccumulator();
                if (ImpactLogController.TryCreateFieldChange(field, before, out var change))
                    changes.Add(change);
                field.ClearEdits();
            }

            var accepted = new List<ImpactPendingRequest>();
            var dropped = new List<object>();
            foreach (var request in frame.Requests)
                if (frame.Chain.Contains(request.Author))
                    dropped.Add(request.Author);
                else
                    accepted.Add(request);

            root.Records.Add(ImpactLogController.CreateFrameRecord(frame, changes, dropped));
            if (accepted.Count == 0)
                return RootStatus.None;

            if (IsExceeded(limits.Width, accepted.Count))
                return Exceed("width", limits.Width, root);
            if (IsExceeded(limits.Depth, frame.Depth + 1))
                return Exceed("depth", limits.Depth, root);

            for (var i = accepted.Count - 1; i >= 0; i--)
            {
                var request = accepted[i].Request;
                frames.Push(new ImpactFrame(request.Source, accepted[i].Capsule, request.Targets,
                    ImpactFrameInput.CollectParticipants(request.Source, request.Targets), request.Metadata,
                    frame.Chain.With(accepted[i].Author)));
            }

            return RootStatus.None;
        }

        /// <summary>
        /// Реакции участников одним списком (каждый участник один раз), приоритет и подпись прочитаны один раз,
        /// порядок — приоритет по убыванию, затем порядок сбора.
        /// </summary>
        private static List<ReactionEntry> CollectReactions(ImpactFrame frame)
        {
            var entries = new List<ReactionEntry>();
            foreach (var participant in frame.Participants)
            foreach (var reaction in participant.Reactions)
                entries.Add(new ReactionEntry(reaction, reaction.Priority, reaction.Signature, entries.Count));

            entries.Sort(ReactionOrder.Instance);
            return entries;
        }

        /// <summary>Включённый лимит превышен: значение больше лимита.</summary>
        private static bool IsExceeded(ImpactLimit limit, int value) => limit.IsEnabled && value > limit.Value;

        /// <summary>Прерывание цепочки лимитом: ошибка в лог, статус «прерван лимитом».</summary>
        private static RootStatus Exceed(string name, ImpactLimit limit, ImpactRoot root)
        {
            ImpactWaveTools.Error(
                $"Impact chain interrupted: {name} limit {limit.Value} exceeded (root source {root.Source.GetType().Name}).");
            return RootStatus.LimitExceeded;
        }

        /// <summary>Реакция кадра с приоритетом и подписью, прочитанными один раз, и порядком сбора.</summary>
        private readonly struct ReactionEntry
        {
            internal readonly IImpactReaction Reaction;
            internal readonly int Priority;
            internal readonly object Signature;
            internal readonly int Order;

            internal ReactionEntry(IImpactReaction reaction, int priority, object signature, int order)
            {
                Reaction = reaction;
                Priority = priority;
                Signature = signature;
                Order = order;
            }
        }

        /// <summary>Приоритет по убыванию, затем порядок сбора по возрастанию — полный порядок, устойчивый к сортировке.</summary>
        private sealed class ReactionOrder : IComparer<ReactionEntry>
        {
            internal static readonly ReactionOrder Instance = new ReactionOrder();

            public int Compare(ReactionEntry x, ReactionEntry y)
            {
                var byPriority = y.Priority.CompareTo(x.Priority);
                return byPriority != 0 ? byPriority : x.Order.CompareTo(y.Order);
            }
        }
    }
}
