using System.Collections.Generic;
using Vortex.BattleSystem.ImpactRules.Abstractions;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.ImpactRules.Model.Runtime;
using Vortex.Core.ImpactWaveSystem.Abstractions;

namespace Vortex.BattleSystem.ImpactRules.Execution
{
    /// <summary>
    /// Обёртка одной логики-реакции действующего носителя для ImpactWave: приоритет логики, подпись «носитель +
    /// реакция» (упакована один раз на запись). Пешка-владелец недоступна на момент кадра — логика не вызывается; иначе —
    /// кадр основы на время вызова и шаг реакции логики. Исключения логики не перехватываются.
    /// </summary>
    internal sealed class CarrierReaction : IImpactReaction
    {
        private readonly BasePawn _ownerPawn;
        private readonly ILogicCarrier _owner;
        private readonly SlotLogic _logic;
        private readonly Signature _signature;

        internal CarrierReaction(BasePawn ownerPawn, ILogicCarrier owner, SlotLogic logic, object signatureBoxed)
        {
            _ownerPawn = ownerPawn;
            _owner = owner;
            _logic = logic;
            _signature = (Signature)signatureBoxed;
            Signature = signatureBoxed;
        }

        /// <inheritdoc />
        public int Priority => _logic.Priority;

        /// <inheritdoc />
        public object Signature { get; }

        /// <inheritdoc />
        public void Invoke(object source, IReadOnlyList<object> targets, object metadata,
            IImpactRequestCollector requests)
        {
            if (!AvailabilityCheck.IsAvailable(_ownerPawn))
                return;

            var callMetadata = (CallMetadata)metadata;
            using (BaseState.EnterFrame(new CurrentFrame(callMetadata, _signature, _signature, requests)))
                _logic.ExecuteReaction(new ReactionContext(_owner, _ownerPawn, (BasePawn)source, targets, callMetadata,
                    Signature, requests));
        }
    }
}
