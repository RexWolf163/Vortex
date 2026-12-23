using System.Collections.Generic;
using Vortex.Core.ImpactWaveSystem.Abstractions;
using Vortex.Core.ImpactWaveSystem.Model;
using Vortex.Core.ImpactWaveSystem.Model.Runtime;

namespace Vortex.Core.ImpactWaveSystem.Controllers
{
    /// <summary>
    /// Сборщик запросов одной реакции: проверяет запрос на новый кадр и кладёт принятый в запросы кадра с подписью
    /// реакции-автора. Создаётся на каждый вызов реакции и закрывается после её возврата.
    /// </summary>
    /// <remarks>
    /// Каждое нарушение — ошибка в лог, запрос не принят: сборщик закрыт; у реакции пустая подпись; источник пуст, не
    /// участник корня или без капсулы; цели пусты; цель — не участник корня. Пропавшая цель (<c>null</c>) допустима:
    /// капсула получит её как есть. Цели копируются, а капсула источника запоминается при добавлении.
    /// </remarks>
    internal sealed class ImpactRequestCollector : IImpactRequestCollector
    {
        /// <summary>Участники корня: источник и цели запроса должны быть среди них.</summary>
        private readonly List<IImpactParticipant> _participants;

        private readonly ImpactFrame _frame;
        private readonly object _author;
        private bool _isOpen = true;

        internal ImpactRequestCollector(List<IImpactParticipant> participants, ImpactFrame frame, object author)
        {
            _participants = participants;
            _frame = frame;
            _author = author;
        }

        /// <summary>Добавить запрос на новый кадр; нарушение — ошибка в лог, запрос не принят.</summary>
        public void Add(ImpactRequest request)
        {
            if (!_isOpen)
            {
                ImpactWaveTools.Error("Frame request rejected: collector used after the reaction returned.");
                return;
            }

            if (_author == null)
            {
                ImpactWaveTools.Error("Frame request rejected: reaction has an empty signature.");
                return;
            }

            var source = request.Source;
            var targets = ImpactFrameInput.CopyTargets(request.Targets);
            var capsule = source?.Capsule;
            var issue = ImpactFrameInput.FindIssue(source, capsule, targets, out _);
            if (issue != null)
            {
                ImpactWaveTools.Error($"Frame request rejected: {issue}.");
                return;
            }

            if (!ImpactFrameInput.IsParticipant(_participants, source))
            {
                ImpactWaveTools.Error("Frame request rejected: source is not a participant of the root.");
                return;
            }

            foreach (var target in targets)
                if (target != null && !ImpactFrameInput.IsParticipant(_participants, target))
                {
                    ImpactWaveTools.Error("Frame request rejected: target is not a participant of the root.");
                    return;
                }

            var accepted = new ImpactRequest(source, targets, request.Metadata);
            _frame.Requests.Add(new ImpactPendingRequest(accepted, capsule, _author));
        }

        /// <summary>Закрыть сборщик после возврата реакции: дальнейшие добавления отклоняются.</summary>
        internal void Close() => _isOpen = false;
    }
}
