using System;
using System.Collections.Generic;
using Vortex.BattleSystem.ImpactRules.Abstractions;
using Vortex.BattleSystem.ImpactRules.Controllers;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.ImpactRules.Model.Enums;
using Vortex.BattleSystem.ImpactRules.Model.Runtime;
using Vortex.Core.ImpactWaveSystem.Abstractions;
using Vortex.Core.ImpactWaveSystem.Controllers;

namespace Vortex.BattleSystem.ImpactRules.Execution
{
    /// <summary>
    /// Постоянная капсула пешки: исполнение исполнителя кадра на одну цель. Порядок: цель не из фактических — ничего,
    /// молча; источник недоступен, нет исполнителя, исполнитель снят (запись набора на момент кадра в членстве, которое
    /// допускает вид), цель недоступна — факт «цель недоступна» и выход; несовпадение понимаемых типов — ошибка в лог и
    /// выход; наложение и снятие — +1 к счётчику действия цели и запись «переход исполнен» в журнал кадра (у цели нет
    /// набора счётчиков — ошибка в лог и выход); эффекты наложения и снятия — переход не допущен по журналу корневого
    /// кадра — выход без логик, допущен — запись «эффекты исполнены» в журнал корневого кадра; затем логики исполнителя
    /// по виду, в порядке слотов. Кадр основы держится на весь вызов.
    /// Исключения логик не перехватываются.
    /// </summary>
    internal sealed class PawnCapsule : IImpactCapsule
    {
        private readonly BasePawn _pawn;
        private readonly List<SlotLogic> _logics = new();

        internal PawnCapsule(BasePawn pawn) => _pawn = pawn;

        /// <inheritdoc />
        public void Apply(object target, object metadata)
        {
            var callMetadata = (CallMetadata)metadata;
            if (target is not BasePawn targetPawn)
            {
                BattleBaseTools.Error($"Цель кадра {target} пуста или не пешка основы — нарушение постановки.");
                return;
            }

            if (!IsActual(callMetadata, targetPawn))
                return;

            var author = callMetadata.ExecutorSignature;
            using (BaseState.EnterFrame(new CurrentFrame(callMetadata, author, null, null)))
                Execute(callMetadata, targetPawn, author);
        }

        private void Execute(CallMetadata metadata, BasePawn target, Signature signature)
        {
            if (!AvailabilityCheck.IsAvailable(_pawn))
            {
                metadata.RecordTargetUnavailable(target, UnavailableReason.SourceUnavailable);
                return;
            }

            var executor = metadata.Executor;
            if (executor == null)
            {
                metadata.RecordTargetUnavailable(target, UnavailableReason.ExecutorMissing);
                return;
            }

            if (!IsExecutorPresent(metadata, executor, out var entry))
            {
                metadata.RecordTargetUnavailable(target, UnavailableReason.ExecutorRemoved);
                return;
            }

            if (!AvailabilityCheck.IsAvailable(target))
            {
                metadata.RecordTargetUnavailable(target, UnavailableReason.TargetUnavailable);
                return;
            }

            if (_logics.Count != 0)
                throw new InvalidOperationException("Повторный вход в капсулу пешки.");

            try
            {
                executor.CollectLogics(metadata.CallKind, _logics);
                foreach (var logic in _logics)
                {
                    if (!logic.Understands(_pawn, target))
                    {
                        BattleBaseTools.Error($"Логика {logic.GetType().Name} не понимает источник {_pawn} или цель " +
                                              $"{target} кадра «{metadata.CallKind}».");
                        return;
                    }
                }

                if (!PassTransition(metadata, entry, target))
                    return;

                foreach (var logic in _logics)
                    logic.ExecuteCapsule(new CapsuleContext(_pawn, target, metadata, signature));
            }
            finally
            {
                _logics.Clear();
            }
        }

        private static bool IsActual(CallMetadata metadata, BasePawn target)
        {
            var actual = metadata.ActualTargets;
            for (var i = 0; i < actual.Count; i++)
                if (ReferenceEquals(actual[i], target))
                    return true;
            return false;
        }

        /// <summary>
        /// Исполнитель на месте — по записи набора источника на момент кадра в членстве, которое допускает вид;
        /// подготовка — носитель основы (записи нет)
        /// </summary>
        private bool IsExecutorPresent(CallMetadata metadata, ILogicCarrier executor, out CarrierEntry entry)
        {
            entry = null;
            var kind = metadata.CallKind;
            if (ReferenceEquals(executor, BaseCarrier.Instance))
                return string.Equals(kind, CallKinds.Init, StringComparison.Ordinal);

            entry = _pawn.FindEntry(executor);
            return entry != null && entry.IsExpectedFor(kind, metadata.Root);
        }

        /// <summary>
        /// Переход перед логиками: наложение и снятие — +1 к счётчику действия цели, запись «переход исполнен» и ссылка
        /// записи набора на идущий корень перехода; отключение и включение — запись «переход исполнен» (без неё делегат
        /// членство не меняет); эффекты наложения и снятия — проверка решения по журналу корневого кадра и запись
        /// «эффекты исполнены»; прочие виды — ничего
        /// </summary>
        /// <returns>
        /// Можно исполнять логики; нет — у цели нет набора счётчиков действия (ошибка в лог от помощника счётчиков,
        /// перехода нет) или переход для кадра эффектов не принят
        /// </returns>
        private static bool PassTransition(CallMetadata metadata, CarrierEntry entry, BasePawn target)
        {
            string counterKey;
            object signature;
            switch (metadata.CallKind)
            {
                case CallKinds.Apply:
                    counterKey = BaseCounterKeys.BuffsApplied;
                    signature = BaseSignatures.Apply;
                    break;
                case CallKinds.Remove:
                    counterKey = BaseCounterKeys.BuffsRemoved;
                    signature = BaseSignatures.Remove;
                    break;
                case CallKinds.Disable:
                case CallKinds.Enable:
                    JournalController.AddBaseRecord(metadata, JournalTags.TransitionExecuted, null);
                    return true;
                case CallKinds.ApplyEffects:
                case CallKinds.RemoveEffects:
                    if (!JournalController.IsTransitionAllowed(metadata.Root))
                        return false;
                    JournalController.AddBaseRecord(metadata.Root.Metadata, JournalTags.EffectsExecuted, null,
                        metadata.CallKind);
                    return true;
                default:
                    return true;
            }

            var counter = target.GetCounter(counterKey);
            if (counter == null)
                return false;

            counter.AddAccumulator(1, signature);
            JournalController.AddBaseRecord(metadata, JournalTags.TransitionExecuted, null);
            entry.SetTransitionRoot(metadata.Root);
            return true;
        }
    }
}
