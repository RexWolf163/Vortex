using System;
using System.Collections.Generic;
using Vortex.BattleSystem.ImpactRules.Abstractions;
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
    /// Команды пешки: единственный вход в расчёт (постановка корня) и единственный способ менять набор носителей и их
    /// статус. Причину корня основа знает сама: команда, вызванная под логикой (в том числе синхронными обработчиками под
    /// ней — подписчиками приёмника фактов), продолжает цепочку подписей и действие её кадра — это поддействие (предел
    /// цепочки ловит циклы через новые экземпляры носителей); команда вне логик начинает новое действие. Вне логик
    /// вызывающий может взять в новый корень метаданные другого корня или их часть (<see cref="RootInheritance"/>;
    /// метаданные — из ссылки на корень): взятая цепочка присоединяет корень к действию источника, корректность такой
    /// передачи — на вызывающем. Команды постановки корня возвращают ссылку на поставленный корень: корень стартует не
    /// раньше следующего кадра приложения или своей очереди, поэтому подписка сразу после команды успевает до завершения.
    /// </summary>
    /// <remarks>
    /// Отказ проверок — ошибка в лог, пустая ссылка или «нет», ничего не изменено; только отказ по пределу цепочки
    /// отмечает пробу испорченной (<see cref="BattleAction.IsBroken"/>). Отказ ImpactWave в самом вызове
    /// (система не готова или уже в сбое) — громкий: сделанное командой откатывается (подключённый призрак убирается,
    /// учёт корня в действии снимается, новое действие без корней не остаётся), исключение уходит вызвавшему. Изменения
    /// списка полей пешки, сделанные из логики, вступают в силу в делегате текущего корня: в пределах кадра списки
    /// участника неизменны.
    /// </remarks>
    public static class PawnCommandController
    {
        /// <summary>
        /// Поставить корень: источник — пешка, цели — все доступные пешки. Виды резерва основы этой командой не ставятся
        /// (ошибка в лог) — для них свои команды.
        /// </summary>
        /// <param name="source">Пешка-источник; доступна</param>
        /// <param name="executor">
        /// Исполнитель — действующий носитель из набора пешки-источника (призрак и отключённый не считаются); может
        /// отсутствовать — капсула запишет «цель недоступна». Не действующий — ошибка в лог
        /// </param>
        /// <param name="callKind">Вид обращения</param>
        /// <param name="actualTargets">Фактические цели — из доступных пешек, без пустых и повторов</param>
        /// <param name="executorData">
        /// Данные исполнителя — основа кладёт их в журнал кадра до его логик («данные постановщика»); null — без записи
        /// </param>
        /// <param name="onComplete">
        /// Продолжение вызвавшего — после работы основы по итогу корня; может отсутствовать (подписка — через ссылку на
        /// корень)
        /// </param>
        /// <param name="inherit">
        /// Части метаданных другого корня; только вне логик (под логикой — ошибка в лог); по умолчанию — ничего
        /// </param>
        /// <param name="kind">
        /// Вид расчёта нового действия: бой или проба. Корень из логики или с переданной цепочкой берёт вид своего
        /// действия; проба в боевом действии — ошибка в лог
        /// </param>
        /// <returns>
        /// Ссылка на поставленный корень; пусто — нарушение контракта (ошибка в лог), продолжение не вызывается
        /// </returns>
        /// <exception cref="InvalidOperationException">ImpactWave не готов или в сбое — отказ в самом вызове</exception>
        /// <remarks>
        /// <para>Продолжение приходит после возврата из команды, вне логик — корень из него начинает новое действие (с
        /// переданной цепочкой — то же). При сбое корня (исключение логики) основа пишет исключение в лог ошибок,
        /// продолжения и рассылок нет: расчёт в сбое до новой сессии. Исключение продолжения — громкий отказ: рассылки
        /// «корень завершён» и учёта действия после него нет; проба испорчена и отменена, но завершается. ImpactWave занят
        /// во время продолжения: подготовка из него отклоняется.</para>
        /// <para>Проба считается в слотах превью, которые основа сбрасывает перед её первым корнем; настоящие значения и
        /// набор носителей не меняются, факты наружу не уходят. Начать её можно, только когда
        /// <see cref="PreviewController.CanStart"/>. Продолжение и «корень завершён» её корня читают слоты; боевой корень
        /// из них — ошибка в лог. Боевой корень, поставленный снаружи, отменяет пробу. Продолжение приходит и у
        /// отменённой: перед следующим корнем её цепочки проверить <see cref="BattleAction.IsCancelled"/> — корень
        /// отменённой пробы не ставится, ошибка в лог.</para>
        /// </remarks>
        public static RootView PlaceRoot(this BasePawn source, ILogicCarrier executor, string callKind,
            IReadOnlyList<BasePawn> actualTargets, object executorData, Action<ImpactRootLog> onComplete,
            RootInheritance inherit = default, CalculationKind kind = CalculationKind.Live)
        {
            if (!Prepare(source, out var roster, out var snapshot))
                return null;

            if (executor != null && source.FindEntry(executor)?.IsExpectedFor(callKind, null) != true)
            {
                BattleBaseTools.Error($"Исполнитель {executor} не действует в наборе пешки-источника {source}: призрак " +
                                      "и отключённый не считаются.");
                return null;
            }

            var metadata = CallMetadataController.ForRoot(roster, snapshot, inherit, executor, callKind, actualTargets,
                executorData, false, kind);
            return metadata == null ? null : Launch(source, snapshot, metadata, null, false, onComplete);
        }

        /// <summary>Подключить носитель призраком и поставить корень «наложение»</summary>
        /// <param name="pawn">Доступная пешка</param>
        /// <param name="carrier">Носитель не в наборе пешки</param>
        /// <param name="executorData">
        /// Данные исполнителя — основа кладёт их в журнал кадра до его логик («данные постановщика»); null — без записи
        /// </param>
        /// <param name="inherit">Части метаданных другого корня; только вне логик; по умолчанию — ничего</param>
        /// <returns>Ссылка на корень «наложение»; пусто — не подключён, ошибка в лог</returns>
        /// <exception cref="InvalidOperationException">
        /// ImpactWave не готов или в сбое — подключение откатывается, исключение уходит вызвавшему
        /// </exception>
        /// <remarks>
        /// Принят ли призрак, решает журнал корневого кадра его корня наложения (есть «переход исполнен» и «эффекты
        /// исполнены», нет «запрещаю переход»): принят — делегат переводит его в «действует», нет — убирает из набора.
        /// </remarks>
        public static RootView AttachCarrier(this BasePawn pawn, ILogicCarrier carrier, object executorData = null,
            RootInheritance inherit = default)
        {
            if (!Prepare(pawn, out var roster, out var snapshot))
                return null;

            var metadata = CallMetadataController.ForRoot(roster, snapshot, inherit, carrier, CallKinds.Apply,
                new[] { pawn }, executorData, true);
            if (metadata == null)
                return null;

            var entry = pawn.AddCarrier(carrier, CarrierStatus.Ghost);
            if (entry == null)
                return null;

            entry.ApplyRoot = metadata.Root;
            PendingFieldsController.Changed(pawn);
            return Launch(pawn, snapshot, metadata, entry, true, null);
        }

        /// <summary>Поставить корень «снятие» для носителя пешки</summary>
        /// <param name="pawn">Доступная пешка</param>
        /// <param name="carrier">Носитель из набора пешки: действует или отключён</param>
        /// <param name="executorData">
        /// Данные исполнителя — основа кладёт их в журнал кадра до его логик («данные постановщика»); null — без записи
        /// </param>
        /// <param name="inherit">Части метаданных другого корня; только вне логик; по умолчанию — ничего</param>
        /// <returns>Ссылка на корень «снятие»; пусто — ошибка в лог (в том числе призрак: его убирает отклонение)</returns>
        /// <exception cref="InvalidOperationException">ImpactWave не готов или в сбое</exception>
        public static RootView DetachCarrier(this BasePawn pawn, ILogicCarrier carrier, object executorData = null,
            RootInheritance inherit = default) =>
            PlaceCarrierRoot(pawn, carrier, CallKinds.Remove, executorData, inherit);

        /// <summary>
        /// Убрать призрака из набора без корня снятия. Парная операция наложения: только из логики действия, которое
        /// подключило призрака (цепочка постановки), и не из кадра его собственного корня наложения — там отказ делается
        /// записью «запрещаю переход». Законное окно — корень наложения ещё в очереди: он исполнится с «цель недоступна:
        /// снят»
        /// </summary>
        /// <param name="pawn">Пешка</param>
        /// <param name="ghost">Призрак, ещё не переведённый в «действует»</param>
        /// <returns>
        /// Убран; нет — не призрак, вызов вне логик или из логики другого действия, или из кадра его собственного корня
        /// наложения (ошибка в лог)
        /// </returns>
        public static bool RejectGhost(this BasePawn pawn, ILogicCarrier ghost)
        {
            if (BaseState.Collecting)
            {
                BattleBaseTools.Error("Отклонение призрака из сбора данных носителя.");
                return false;
            }

            var entry = pawn.FindEntry(ghost);
            if (entry == null || entry.Status != CarrierStatus.Ghost)
            {
                BattleBaseTools.Error($"Носитель {ghost} не призрак пешки {pawn}.");
                return false;
            }

            if (BaseState.Frame is not { } frame || !ReferenceEquals(frame.Metadata.Action, entry.ApplyRoot.Action))
            {
                BattleBaseTools.Error($"Призрака {ghost} отклоняет только логика действия, которое его подключило.");
                return false;
            }

            if (ReferenceEquals(frame.Metadata.Root, entry.ApplyRoot))
            {
                BattleBaseTools.Error($"Призрак {ghost} отклоняется в своём корне наложения записью «запрещаю " +
                                      "переход», не командой.");
                return false;
            }

            pawn.RemoveEntry(entry);
            PendingFieldsController.Changed(pawn);
            return true;
        }

        /// <summary>Поставить корень «отключение» — глобальное отключение носителя</summary>
        /// <param name="pawn">Доступная пешка</param>
        /// <param name="carrier">Действующий носитель из набора пешки</param>
        /// <param name="executorData">
        /// Данные исполнителя — основа кладёт их в журнал кадра до его логик («данные постановщика»); null — без записи
        /// </param>
        /// <param name="inherit">Части метаданных другого корня; только вне логик; по умолчанию — ничего</param>
        /// <returns>Ссылка на корень «отключение»; пусто — ошибка в лог</returns>
        /// <exception cref="InvalidOperationException">ImpactWave не готов или в сбое</exception>
        public static RootView DisableCarrier(this BasePawn pawn, ILogicCarrier carrier, object executorData = null,
            RootInheritance inherit = default) =>
            PlaceCarrierRoot(pawn, carrier, CallKinds.Disable, executorData, inherit);

        /// <summary>Поставить корень «включение» — вернуть носитель в «действует»</summary>
        /// <param name="pawn">Доступная пешка</param>
        /// <param name="carrier">Отключённый носитель из набора пешки</param>
        /// <param name="executorData">
        /// Данные исполнителя — основа кладёт их в журнал кадра до его логик («данные постановщика»); null — без записи
        /// </param>
        /// <param name="inherit">Части метаданных другого корня; только вне логик; по умолчанию — ничего</param>
        /// <returns>Ссылка на корень «включение»; пусто — ошибка в лог</returns>
        /// <exception cref="InvalidOperationException">ImpactWave не готов или в сбое</exception>
        public static RootView EnableCarrier(this BasePawn pawn, ILogicCarrier carrier, object executorData = null,
            RootInheritance inherit = default) =>
            PlaceCarrierRoot(pawn, carrier, CallKinds.Enable, executorData, inherit);

        /// <summary>
        /// Подготовка: синхронный вызов корня пешки на себя с носителем основы — первый расчёт с её участием, сам
        /// значений не пишет (начальные заданы при создании пешки); своё действие из одного корня, завершено к возврату, ссылки на корень нет. Только до расчёта: пешке,
        /// ставшей доступной посреди расчёта, не нужна
        /// </summary>
        /// <param name="pawn">Доступная пешка</param>
        /// <returns>
        /// Подготовлена; нет — оркестратор занят (в том числе асинхронным корнем, поставленным в этом же кадре), идёт
        /// оповещение о простое (ошибку пишет ImpactWave) или нарушение контракта (ошибка в лог)
        /// </returns>
        /// <exception cref="InvalidOperationException">ImpactWave не готов или в сбое</exception>
        /// <remarks>
        /// Исключение логики синхронного корня пробрасывается вызвавшему. Метод экземпляра <c>Init()</c> у наследника
        /// пешки скрывает эту команду при вызове через тип наследника.
        /// </remarks>
        public static bool Init(this BasePawn pawn)
        {
            if (!Prepare(pawn, out var roster, out var snapshot))
                return false;

            var metadata = CallMetadataController.ForRoot(roster, snapshot, default, BaseCarrier.Instance,
                CallKinds.Init, new[] { pawn }, null, true);
            if (metadata == null)
                return false;

            var action = metadata.Action;
            ActionController.RootPlaced(action);
            var ticket = new RootTicket(metadata.Root, pawn, null, null);
            var isDelivered = false;
            try
            {
                var isDone = ImpactWaveBus.RunImmediate(pawn, snapshot, metadata, log =>
                {
                    isDelivered = true;
                    RootDelegateController.Run(log, ticket);
                });
                if (!isDone)
                    ActionController.RootWithdrawn(action);
                return isDone;
            }
            catch
            {
                // Лог доставлен — учёт корня уже закрыл делегат, в том числе при своём исключении.
                if (!isDelivered)
                    ActionController.RootWithdrawn(action);
                throw;
            }
        }

        /// <summary>
        /// Заполнение: подключить носитель из сохранения вне расчёта, до подготовки, сразу в сохранённом статусе
        /// </summary>
        /// <param name="pawn">Пешка</param>
        /// <param name="carrier">Носитель из сохранения</param>
        /// <param name="status">Сохранённое членство: «действует» или «отключён»; призрак — ошибка в лог</param>
        /// <returns>Подключён; нет — расчёт идёт или нарушение контракта (ошибка в лог)</returns>
        public static bool FillCarrier(this BasePawn pawn, ILogicCarrier carrier, CarrierStatus status)
        {
            if (BaseState.Collecting || ImpactWaveBus.IsBusy)
            {
                BattleBaseTools.Error($"Заполнение пешки {pawn} во время расчёта.");
                return false;
            }

            if (status is not (CarrierStatus.Active or CarrierStatus.Disabled))
            {
                BattleBaseTools.Error($"Заполнение носителем {carrier} в статусе «{status}»: только «действует» или " +
                                      "«отключён».");
                return false;
            }

            var entry = pawn.AddCarrier(carrier, status);
            if (entry == null)
                return false;

            if (status == CarrierStatus.Active)
            {
                try
                {
                    PawnReactionController.EnterActive(pawn, entry);
                }
                catch
                {
                    pawn.RemoveEntry(entry);
                    throw;
                }
            }

            PendingFieldsController.Changed(pawn);
            PawnReactionController.Rebuild(pawn);
            return true;
        }

        /// <summary>
        /// Корень команды носителя «снятие», «отключение», «включение»: запись носителя в наборе в статусе, который
        /// допускает вид (снятие — «действует» или «отключён», отключение — «действует», включение — «отключён»)
        /// </summary>
        private static RootView PlaceCarrierRoot(BasePawn pawn, ILogicCarrier carrier, string callKind,
            object executorData, in RootInheritance inherit)
        {
            if (!Prepare(pawn, out var roster, out var snapshot))
                return null;

            var entry = pawn.FindEntry(carrier);
            if (entry == null || !entry.IsExpectedFor(callKind, null))
            {
                BattleBaseTools.Error($"Носитель {carrier} пешки {pawn} не в статусе, допускающем «{callKind}».");
                return null;
            }

            var metadata = CallMetadataController.ForRoot(roster, snapshot, inherit, carrier, callKind,
                new[] { pawn }, executorData, true);
            return metadata == null ? null : Launch(pawn, snapshot, metadata, entry, false, null);
        }

        /// <summary>
        /// Что мешает любой команде постановки корня, боевой и пробной, сейчас; null — ничего. Остальное зависит от самой
        /// команды и проверяется в ней
        /// </summary>
        internal static string GetCommandObstacle()
        {
            if (BaseState.Collecting)
                return "Команда пешки из сбора данных носителя";
            return BaseState.Roster == null ? "Команда пешки без зарегистрированного списка доступных пешек" : null;
        }

        /// <summary>
        /// Общие проверки команд постановки корня: не из сбора данных носителя; список доступных пешек зарегистрирован;
        /// не из кадра подготовки; снимок — копия списка на момент команды, без пустых и повторов; пешка в снимке
        /// </summary>
        private static bool Prepare(BasePawn source, out IPawnRoster roster, out BasePawn[] snapshot)
        {
            snapshot = null;
            roster = BaseState.Roster;
            if (GetCommandObstacle() is { } obstacle)
            {
                BattleBaseTools.Error($"{obstacle}.");
                return false;
            }

            if (BaseState.Frame is { } frame && RootDelegateController.IsInitAction(frame.Metadata.Action))
            {
                BattleBaseTools.Error("Корень из кадра подготовки: подготовка ничего не ставит.");
                return false;
            }

            snapshot = AvailabilityCheck.Snapshot(roster.Pawns);
            if (snapshot == null)
                return false;

            if (source != null && AvailabilityCheck.Contains(snapshot, source))
                return true;

            BattleBaseTools.Error($"Пешка {source} недоступна.");
            return false;
        }

        /// <summary>
        /// Постановка корня после проверок — все изменения до вызова ImpactWave: +1 идущий у действия, вне логик — наборы
        /// счётчиков пешкам снимка без набора (у пробы — со сбросом слотов); затем асинхронный вызов с делегатом корня и, у
        /// боевого корня, отмена идущей пробы. Исключение постановки (в том числе отказ ImpactWave) — откат (наборы, +1,
        /// призрак команды наложения) и проброс
        /// </summary>
        private static RootView Launch(BasePawn source, BasePawn[] snapshot, CallMetadata metadata, CarrierEntry entry,
            bool rollbackEntry, Action<ImpactRootLog> onComplete)
        {
            var action = metadata.Action;
            var added = new List<BasePawn>();
            ActionController.RootPlaced(action);

            var ticket = new RootTicket(metadata.Root, source, entry, onComplete);
            try
            {
                if (BaseState.Frame == null)
                    ActionController.AttachMissingCounters(action, snapshot, added);
                ImpactWaveBus.RunQueued(source, snapshot, metadata, log => RootDelegateController.Run(log, ticket),
                    exception => RootDelegateController.ReportFailure(exception, ticket), action.CancellationToken,
                    action.Kind);
            }
            catch
            {
                ActionController.RootWithdrawn(action);
                ActionController.DetachCounters(action, added);
                if (rollbackEntry)
                {
                    source.RemoveEntry(entry);
                    PendingFieldsController.Changed(source);
                }

                throw;
            }

            if (action.Kind == CalculationKind.Live)
                PreviewController.CancelRunning();
            return metadata.Root;
        }
    }
}
