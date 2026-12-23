using System.Collections.Generic;
using Vortex.BattleSystem.ImpactRules.Controllers;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.ImpactRules.Model.Runtime;
using Vortex.BattleSystem.ImpactRules.Settings;
using Vortex.Core.ImpactWaveSystem.Abstractions;

namespace Vortex.BattleSystem.ImpactRules.Execution
{
    /// <summary>
    /// Реакция основы (0) пешки: логика валидатора из настроек основы под кадром основы; владелец — носитель основы.
    /// Пустой слот валидатора — ничего; пешка недоступна — ничего.
    /// </summary>
    internal sealed class ValidatorReaction : IImpactReaction
    {
        private readonly BasePawn _pawn;

        internal ValidatorReaction(BasePawn pawn) => _pawn = pawn;

        /// <inheritdoc />
        public int Priority => ReservedPriority.Validator;

        /// <inheritdoc />
        public object Signature => BaseSignatures.ValidatorReactionBoxed;

        /// <inheritdoc />
        public void Invoke(object source, IReadOnlyList<object> targets, object metadata,
            IImpactRequestCollector requests)
        {
            ValidatorLogic validator = BattleBaseSettingsController.Get().Validator;
            if (validator == null || !AvailabilityCheck.IsAvailable(_pawn))
                return;

            var callMetadata = (CallMetadata)metadata;
            using (BaseState.EnterFrame(new CurrentFrame(callMetadata, BaseSignatures.ValidatorReaction,
                       BaseSignatures.ValidatorReaction, requests)))
                validator.ExecuteReaction(new ReactionContext(BaseCarrier.Instance, _pawn, (BasePawn)source, targets,
                    callMetadata, Signature, requests));
        }
    }
}
