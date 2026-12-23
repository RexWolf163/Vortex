using System;
using System.Collections.Generic;
using Vortex.BattleSystem.ImpactRules.Controllers;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.ImpactRules.Model.Runtime;
using Vortex.BattleSystem.ImpactRules.Settings;
using Vortex.Core.ImpactWaveSystem.Abstractions;

namespace Vortex.BattleSystem.ImpactRules.Execution
{
    /// <summary>
    /// Реакция основы (100) пешки на один вид перехода — наложение или снятие (у пешки их две, у каждой своя подпись):
    /// в корневом кадре своего вида, где эта пешка — источник и она доступна, и в журнале кадра есть «переход исполнен»
    /// (капсула исполнилась), ставит дочерний кадр эффектов этого вида с тем же исполнителем на эту пешку. Принят ли
    /// переход, решает капсула кадра эффектов по закрытому кадру — к тому моменту все реакции кадра отработали.
    /// </summary>
    internal sealed class BaseEffectsReaction : IImpactReaction
    {
        private readonly BasePawn _pawn;
        private readonly string _transitionKind;
        private readonly string _effectsKind;
        private readonly Signature _signature;

        private BaseEffectsReaction(BasePawn pawn, string transitionKind, string effectsKind, Signature signature)
        {
            _pawn = pawn;
            _transitionKind = transitionKind;
            _effectsKind = effectsKind;
            _signature = signature;
            Signature = signature;
        }

        /// <summary>Реакция эффектов наложения пешки</summary>
        internal static BaseEffectsReaction ForApply(BasePawn pawn) =>
            new(pawn, CallKinds.Apply, CallKinds.ApplyEffects, BaseSignatures.ApplyEffectsReaction);

        /// <summary>Реакция эффектов снятия пешки</summary>
        internal static BaseEffectsReaction ForRemove(BasePawn pawn) =>
            new(pawn, CallKinds.Remove, CallKinds.RemoveEffects, BaseSignatures.RemoveEffectsReaction);

        /// <inheritdoc />
        public int Priority => ReservedPriority.BaseEffects;

        /// <inheritdoc />
        public object Signature { get; }

        /// <inheritdoc />
        public void Invoke(object source, IReadOnlyList<object> targets, object metadata,
            IImpactRequestCollector requests)
        {
            if (!ReferenceEquals(source, _pawn) || metadata is not CallMetadata callMetadata ||
                !string.Equals(callMetadata.CallKind, _transitionKind, StringComparison.Ordinal) ||
                !AvailabilityCheck.IsAvailable(_pawn) ||
                !JournalController.HasTag(callMetadata, JournalTags.TransitionExecuted))
                return;

            using (BaseState.EnterFrame(new CurrentFrame(callMetadata, _signature, _signature, requests)))
                ChildFrameController.RequestBaseFrame(_pawn, targets, callMetadata.Executor, _effectsKind);
        }
    }
}
