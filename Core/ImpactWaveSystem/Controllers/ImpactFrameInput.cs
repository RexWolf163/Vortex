using System;
using System.Collections.Generic;
using Vortex.Core.ImpactWaveSystem.Abstractions;

namespace Vortex.Core.ImpactWaveSystem.Controllers
{
    /// <summary>
    /// Правила входа кадра — корневого и запрошенного реакцией: копия целей, годность источника и целей, состав
    /// участников. Как отказать при негодном входе, решает вызывающий.
    /// </summary>
    internal static class ImpactFrameInput
    {
        /// <summary>Копия целей на момент запроса, только для чтения; целей нет — пустая.</summary>
        /// <param name="targets">Цели, как переданы.</param>
        internal static IReadOnlyList<IImpactParticipant> CopyTargets(IReadOnlyList<IImpactParticipant> targets)
        {
            var copy = new IImpactParticipant[targets?.Count ?? 0];
            for (var i = 0; i < copy.Length; i++)
                copy[i] = targets[i];
            return Array.AsReadOnly(copy);
        }

        /// <summary>
        /// Чем негоден вход: нет источника, у источника нет капсулы, нет целей. Пропавшая цель (<c>null</c> в списке)
        /// допустима.
        /// </summary>
        /// <param name="source">Источник кадра.</param>
        /// <param name="capsule">Капсула источника, прочитанная один раз: с ней кадр и исполнится.</param>
        /// <param name="targets">Копия целей.</param>
        /// <param name="parameter">Негодная часть входа — имя параметра; вход годен — <c>null</c>.</param>
        /// <returns>Причина для сообщения; <c>null</c> — вход годен.</returns>
        internal static string FindIssue(IImpactSource source, IImpactCapsule capsule,
            IReadOnlyList<IImpactParticipant> targets, out string parameter)
        {
            parameter = nameof(source);
            if (source == null)
                return "source is empty";
            if (capsule == null)
                return "source has no capsule";

            parameter = nameof(targets);
            if (targets.Count == 0)
                return "targets are empty";

            parameter = null;
            return null;
        }

        /// <summary>Участники: источник, затем цели без повторов по ссылке; пропавшие цели пропускаются.</summary>
        /// <param name="source">Источник.</param>
        /// <param name="targets">Копия целей.</param>
        internal static List<IImpactParticipant> CollectParticipants(IImpactSource source,
            IReadOnlyList<IImpactParticipant> targets)
        {
            var participants = new List<IImpactParticipant> { source };
            foreach (var target in targets)
                if (target != null && !IsParticipant(participants, target))
                    participants.Add(target);
            return participants;
        }

        /// <summary>Входит в список участников — сравнение по ссылке.</summary>
        /// <param name="participants">Участники.</param>
        /// <param name="candidate">Кого ищут.</param>
        internal static bool IsParticipant(List<IImpactParticipant> participants, IImpactParticipant candidate)
        {
            foreach (var known in participants)
                if (ReferenceEquals(known, candidate))
                    return true;
            return false;
        }
    }
}
