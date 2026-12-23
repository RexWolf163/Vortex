using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.Battle.Abstractions;
using Vortex.BattleSystem.Examples.TurnFlow.Logics;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Abstractions;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.Core.ImpactWaveSystem.Model;

namespace Vortex.BattleSystem.Examples.TurnFlow.Carriers
{
    /// <summary>
    /// Носитель очереди ходов на Наблюдателе: исполнитель волн хода. Отдаёт логику нового отсчёта на расстановку и
    /// начало хода, логику сдвига — на сдвиг времени; конец хода капсулы не имеет — волна сигнал для реакций черт.
    /// Полей и реакций нет.
    /// </summary>
    internal sealed class TurnFlowCarrier : ILogicCarrier
    {
        private static readonly ImpactField[] NoFields = new ImpactField[0];

        /// <inheritdoc />
        public IReadOnlyList<ImpactField> ManagedFields => NoFields;

        /// <inheritdoc />
        public void CollectLogics(string callKind, List<SlotLogic> buffer)
        {
            if (string.Equals(callKind, ExampleCallKinds.CountdownSet, StringComparison.Ordinal) ||
                string.Equals(callKind, ExampleCallKinds.TurnStart, StringComparison.Ordinal))
                buffer.Add(NewCountdownLogic.Instance);
            else if (string.Equals(callKind, ExampleCallKinds.TimeAdvance, StringComparison.Ordinal))
                buffer.Add(TimeAdvanceLogic.Instance);
        }

        /// <inheritdoc />
        public void CollectReactions(List<SlotLogic> buffer)
        {
        }

        /// <inheritdoc />
        public override string ToString() => "носитель очереди ходов";
    }

    /// <summary>Поставщик носителя очереди ходов: новый носитель на каждый бой; помнит текущий</summary>
    internal sealed class TurnFlowCarrierProvider : IObserverCarrierProvider
    {
        /// <summary>Носитель текущего боя; null — бой ещё не брал носитель</summary>
        internal TurnFlowCarrier Current { get; private set; }

        /// <inheritdoc />
        public ILogicCarrier CreateCarrier()
        {
            Current = new TurnFlowCarrier();
            return Current;
        }
    }
}
