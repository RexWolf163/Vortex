using System.Collections.Generic;
using Vortex.BattleSystem.Examples.AbilityLogics.Logics;
using Vortex.BattleSystem.Examples.Battle.Abstractions;
using Vortex.BattleSystem.ImpactRules.Abstractions;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.Core.ImpactWaveSystem.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Carriers
{
    /// <summary>
    /// Носитель способностей на Наблюдателе: три реакции — «шаг запуска начал расчёт», «учёт действий», «новый ход».
    /// Полей и логик капсулы нет, волн он не ставит.
    /// </summary>
    internal sealed class AbilityLogicsCarrier : ILogicCarrier
    {
        private static readonly ImpactField[] NoFields = new ImpactField[0];

        /// <inheritdoc />
        public IReadOnlyList<ImpactField> ManagedFields => NoFields;

        /// <inheritdoc />
        public void CollectLogics(string callKind, List<SlotLogic> buffer)
        {
        }

        /// <inheritdoc />
        public void CollectReactions(List<SlotLogic> buffer)
        {
            buffer.Add(LaunchStepSignal.Instance);
            buffer.Add(ActionCountLogic.Instance);
            buffer.Add(ActionCountReset.Instance);
        }

        /// <inheritdoc />
        public override string ToString() => "носитель способностей";
    }

    /// <summary>Поставщик носителя способностей: новый носитель на каждый бой</summary>
    internal sealed class AbilityLogicsCarrierProvider : IObserverCarrierProvider
    {
        /// <inheritdoc />
        public ILogicCarrier CreateCarrier() => new AbilityLogicsCarrier();
    }
}
