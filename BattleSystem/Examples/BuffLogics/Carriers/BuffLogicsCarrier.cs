using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.Battle.Abstractions;
using Vortex.BattleSystem.Examples.BuffLogics.Logics;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Abstractions;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.Core.ImpactWaveSystem.Model;

namespace Vortex.BattleSystem.Examples.BuffLogics.Carriers
{
    /// <summary>
    /// Носитель службы баффов на Наблюдателе: гашение баффов погибших и пересчёт характеристик — по реакции и по логике
    /// капсулы на каждое. Полей и настроек нет.
    /// </summary>
    internal sealed class BuffLogicsCarrier : ILogicCarrier
    {
        private static readonly ImpactField[] NoFields = new ImpactField[0];

        /// <inheritdoc />
        public IReadOnlyList<ImpactField> ManagedFields => NoFields;

        /// <inheritdoc />
        public void CollectLogics(string callKind, List<SlotLogic> buffer)
        {
            if (string.Equals(callKind, ExampleCallKinds.BuffRemaining, StringComparison.Ordinal))
                buffer.Add(OwnerDeathLogic.Instance);
            else if (string.Equals(callKind, ExampleCallKinds.CharacteristicRecalc, StringComparison.Ordinal))
                buffer.Add(CharacteristicRecalcLogic.Instance);
        }

        /// <inheritdoc />
        public void CollectReactions(List<SlotLogic> buffer)
        {
            buffer.Add(OwnerDeathReaction.Instance);
            buffer.Add(CharacteristicRecalcReaction.Instance);
        }

        /// <inheritdoc />
        public override string ToString() => "носитель службы баффов";
    }

    /// <summary>Поставщик носителя службы баффов: новый носитель на каждый бой; помнит последний выданный</summary>
    internal sealed class BuffLogicsCarrierProvider : IObserverCarrierProvider
    {
        /// <summary>
        /// Последний выданный носитель: пока бой идёт — носитель этого боя, после боя — прежний, до следующего; null — в
        /// этой сессии бой носитель ещё не брал
        /// </summary>
        internal BuffLogicsCarrier Current { get; private set; }

        /// <inheritdoc />
        public ILogicCarrier CreateCarrier()
        {
            Current = new BuffLogicsCarrier();
            return Current;
        }
    }
}
