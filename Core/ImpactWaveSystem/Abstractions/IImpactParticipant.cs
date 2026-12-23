using System.Collections.Generic;
using Vortex.Core.ImpactWaveSystem.Model;

namespace Vortex.Core.ImpactWaveSystem.Abstractions
{
    /// <summary>То, что оркестратор знает об участнике: его управляемые поля и его реакции.</summary>
    /// <remarks>
    /// <list type="number">
    /// <item>Реализует потребитель; к этому интерфейсу обращается только оркестратор — капсулы и реакции его не используют.</item>
    /// <item>Оба списка неизменны в пределах кадра.</item>
    /// <item>Порядок реакций в списке решает ничью при равном приоритете.</item>
    /// </list>
    /// </remarks>
    public interface IImpactParticipant
    {
        /// <summary>Управляемые поля участника.</summary>
        IReadOnlyList<ImpactField> Fields { get; }

        /// <summary>Реакции участника.</summary>
        IReadOnlyList<IImpactReaction> Reactions { get; }
    }
}
