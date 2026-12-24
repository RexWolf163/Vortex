using System;
using Vortex.BattleSystem.ImpactRules.Execution;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.ImpactRules.Model.Enums;
using Vortex.BattleSystem.ImpactRules.Model.Runtime;
using Vortex.Core.ImpactWaveSystem.Bus;
using Vortex.Core.ImpactWaveSystem.Model;
using Vortex.Core.ImpactWaveSystem.Model.Enums;

namespace Vortex.BattleSystem.ImpactRules.Controllers
{
    /// <summary>
    /// Делегат корня — работа основы по итогу корня в фиксированном порядке: отложенная публикация полей и наборы
    /// счётчиков доступным пешкам без набора; работа по виду корня (переход носителя по записи из постановки, решение — по
    /// журналу корневого кадра); реактивные значения параметров и событие о носителях; продолжение вызвавшего; «корень
    /// завершён»; учёт действия. Сбой корня (вместо лога пришло исключение) — ошибка в лог, делегата нет: корень и действие навсегда
    /// «идут». Исключение продолжения, подписчика или сбора реакций носителя — громкий отказ (у асинхронного корня его
    /// пишет в лог ошибок ImpactWave), дальнейших шагов нет, кроме завершения превью; запись носителя остаётся в прежнем
    /// членстве.
    /// </summary>
    /// <remarks>
    /// Делегат отрабатывает раньше следующего корня очереди: ImpactWave вызывает обработчик итога до его старта. На этом
    /// держится, что следующий корень видит опубликованные поля и новое членство носителя.
    /// </remarks>
    internal static class RootDelegateController
    {
        /// <summary>Сбой асинхронного корня: лога не будет, причина — в лог ошибок</summary>
        internal static void ReportFailure(Exception exception, in RootTicket ticket) =>
            BattleBaseTools.Error($"Сбой корня «{ticket.Root.Metadata.CallKind}» пешки {ticket.Source}: {exception}");

        /// <summary>
        /// Делегат по итогу корня, по порядку: публикация отложенного и наборы счётчиков; переход носителя; реактивные
        /// значения параметров и событие о смене носителей; продолжение вызвавшего; «корень завершён»; учёт действия.
        /// Только вне кадра. До всего этого действию дописывается журнал корня; корень, который оборвал предел волны, портит действие, корень, удалённый
        /// опусканием признака превью, — отменяет: продолжение обе отметки уже видит. Исключение до учёта: боевое действие
        /// навсегда остаётся «идёт», превью испорчено, но завершается, хотя сорванный корень остаётся «идёт». Исключение
        /// подписчика завершения в этот момент пишется в лог, наружу уходит исходное
        /// </summary>
        internal static void Run(ImpactRootLog log, in RootTicket ticket)
        {
            if (BaseState.Frame != null)
                throw new InvalidOperationException("Делегат корня изнутри кадра.");

            var root = ticket.Root;
            var action = root.Action;

            var isAccounted = false;
            try
            {
                action.AddRootLog(log);
                if (log.Status == RootStatus.LimitExceeded)
                    action.Break();
                if (log.Status == RootStatus.Cancelled)
                    action.Cancel();

                PendingFieldsController.Flush();
                if (!IsInitAction(action) && BaseState.Roster is { } roster &&
                    AvailabilityCheck.Snapshot(roster.Pawns) is { } pawns)
                    ActionController.AttachMissingCounters(action, pawns, null);

                if (ticket.Entry != null)
                    ApplyTransition(ticket);

                ParameterValueController.PublishRoot(log);
                CarrierNotifyController.Publish();

                ticket.OnComplete?.Invoke(log);

                root.Complete(log.Status);
                root.CallOnCompleted();

                isAccounted = true;
                ActionController.RootDone(action);
            }
            catch
            {
                if (!isAccounted)
                    LoseRoot(action);
                throw;
            }
        }

        /// <summary>
        /// Делегат корня превью оборван исключением: действие испорчено, корень снят с учёта — ждущий итога получит
        /// завершение. Боевое действие остаётся «идёт». Своё исключение исходного не заменяет
        /// </summary>
        private static void LoseRoot(BattleAction action)
        {
            if (action.Kind == CalculationKind.Live)
                return;

            PreviewController.MarkIncomplete(action);
            try
            {
                ActionController.RootDone(action);
            }
            catch (Exception exception)
            {
                BattleBaseTools.Error($"Исключение в завершении сорванного превью: {exception}");
            }
        }

        /// <summary>Действие подготовки: его первый корень — вида «подготовка»</summary>
        internal static bool IsInitAction(BattleAction action) =>
            string.Equals(action.FirstRoot?.Metadata.CallKind, CallKinds.Init, StringComparison.Ordinal);

        /// <summary>
        /// Работа по виду: запись из постановки ещё в наборе и в ожидаемом членстве — переход; иначе ничего. Наложение и
        /// снятие решаются по журналу корневого кадра (есть «переход исполнен» и «эффекты исполнены», нет «запрещаю
        /// переход»): наложение принято — «действует», нет — запись убрана; снятие принято — запись убрана, нет — членство
        /// прежнее; идущий переход записи сбрасывается. Отключение и включение — смена членства, только если капсула
        /// исполнилась (в журнале есть «переход исполнен»); нет — членство прежнее, о недоступности владелец расчёта узнал
        /// из факта «цель недоступна» и решает сам
        /// </summary>
        private static void ApplyTransition(in RootTicket ticket)
        {
            var pawn = ticket.Source;
            var entry = ticket.Entry;
            var root = ticket.Root;
            var kind = root.Metadata.CallKind;
            if (!pawn.ContainsEntry(entry) || !entry.IsExpectedFor(kind, root))
                return;

            switch (kind)
            {
                case CallKinds.Apply:
                case CallKinds.Remove:
                    var accepted = JournalController.IsTransitionAccepted(root);
                    if (ReferenceEquals(entry.TransitionRoot, root))
                        entry.ClearTransitionRoot();

                    if (kind == CallKinds.Apply)
                    {
                        if (accepted)
                            Activate(pawn, entry);
                        else
                        {
                            pawn.RemoveEntry(entry);
                            PendingFieldsController.Changed(pawn);
                        }
                    }
                    else if (accepted)
                    {
                        pawn.RemoveEntry(entry);
                        PawnReactionController.LeaveActive(entry);
                        PendingFieldsController.Changed(pawn);
                        PawnReactionController.Rebuild(pawn);
                    }

                    return;

                case CallKinds.Disable:
                    if (!JournalController.HasTag(root.Metadata, JournalTags.TransitionExecuted))
                        return;
                    pawn.SetStatus(entry, CarrierStatus.Disabled);
                    PawnReactionController.LeaveActive(entry);
                    PawnReactionController.Rebuild(pawn);
                    return;

                case CallKinds.Enable:
                    if (!JournalController.HasTag(root.Metadata, JournalTags.TransitionExecuted))
                        return;
                    Activate(pawn, entry);
                    return;
            }
        }

        /// <summary>Носитель записи в «действует»: сначала обёртки реакций, затем статус и пересборка списка</summary>
        private static void Activate(BasePawn pawn, CarrierEntry entry)
        {
            PawnReactionController.EnterActive(pawn, entry);
            pawn.SetStatus(entry, CarrierStatus.Active);
            PawnReactionController.Rebuild(pawn);
        }
    }

    /// <summary>
    /// Постановка корня для делегата: ссылка на корень, пешка-источник, запись набора (только у команд носителя) и
    /// продолжение вызвавшего
    /// </summary>
    internal readonly struct RootTicket
    {
        internal RootTicket(RootView root, BasePawn source, CarrierEntry entry, Action<ImpactRootLog> onComplete)
        {
            Root = root;
            Source = source;
            Entry = entry;
            OnComplete = onComplete;
        }

        /// <summary>Ссылка на корень</summary>
        internal RootView Root { get; }

        /// <summary>Пешка-источник</summary>
        internal BasePawn Source { get; }

        /// <summary>Запись набора, которую меняет корень; null — корень не команды носителя</summary>
        internal CarrierEntry Entry { get; }

        /// <summary>Продолжение вызвавшего; может отсутствовать</summary>
        internal Action<ImpactRootLog> OnComplete { get; }
    }
}
