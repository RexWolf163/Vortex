using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.Battle.Abstractions;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Examples.Battle.Model;
using Vortex.BattleSystem.Examples.Battle.Model.Enums;
using Vortex.BattleSystem.Examples.Battle.Processes;
using Vortex.BattleSystem.Examples.Battle.Settings;
using Vortex.BattleSystem.ImpactRules.Abstractions;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.Core.ImpactWaveSystem.Bus;
using Vortex.Core.ImpactWaveSystem.Model;

namespace Vortex.BattleSystem.Examples.Battle.Controllers
{
    /// <summary>
    /// Контроллер боя — вход операций, которые шина передаёт основной логике, и держатель единственного экземпляра
    /// модели боя. Проверяет вызов (рассылка событий боя, этап, занятость ImpactWave, настройки, вход) и передаёт
    /// работу узлам областей; пишет модель не он, а машина состояний и узлы через <see cref="BattleDataController"/>.
    /// </summary>
    /// <remarks>
    /// Смысл каждой операции, её допустимые этапы и ответ — в описании одноимённого фасада <see cref="BattleBus"/>.
    /// Каждая операция выполняется шагом боя целиком. Из рассылки событий боя и изнутри шага боя (из кода, который
    /// бой вызвал сам) операции отклоняются, кроме заявок исхода и изгнания вне рассылки; при поднятом признаке превью —
    /// все, кроме перевода в «Отказ» и корней от Наблюдателя. Отказ операции — ошибка в лог и <c>false</c>, состояние не
    /// меняется. Исключение узла — «Отказ» (в «выключен» — ошибка в лог); ответ <c>true</c> — только если бой не ушёл в
    /// «Отказ».
    /// </remarks>
    internal static class BattleController
    {
        /// <summary>Модель боя — один экземпляр на домен: очищается, а не пересоздаётся</summary>
        internal static readonly BattleData Data = new();

        /// <summary>Старт из состава — <see cref="BattleBus.StartFromSetup"/></summary>
        /// <param name="setup">Состав боя</param>
        internal static bool StartFromSetup(BattleSetup setup) => Transition(nameof(StartFromSetup), () =>
        {
            if (!CheckCall(nameof(StartFromSetup), true, BattleState.Off, BattleState.AwaitingConfirmation))
                return false;
            var config = GetConfig(nameof(StartFromSetup));
            if (config == null || !BattleSetupController.Check(setup, config.MaxPawnsPerSide))
                return false;

            var extensions = BattleExtensionController.Create(config.BattleExtensions, setup.Extensions,
                out var problem);
            if (extensions == null)
                return Refuse(nameof(StartFromSetup), problem);

            return StartLoad(
                new BattleLoadFromDataProcess(setup, config.HpShare, config.ManaShare, config.PawnExtensions), config,
                null, extensions);
        });

        /// <summary>Старт из строки сохранения — <see cref="BattleBus.StartFromSave"/></summary>
        /// <param name="save">Строка снимка боя</param>
        internal static bool StartFromSave(string save) => Transition(nameof(StartFromSave), () =>
        {
            if (!CheckCall(nameof(StartFromSave), true, BattleState.Off))
                return false;
            var config = GetConfig(nameof(StartFromSave));
            if (config == null)
                return false;

            var snapshot = BattleSnapshotCodec.Read(save, out var problem);
            var failure = problem != null
                ? $"строка снимка битая: {problem}"
                : BattleSlotsController.FindLoadProblem(snapshot);
            Dictionary<Type, IBattleExtension> extensions = null;
            if (failure == null)
                extensions = BattleExtensionController.Restore(config.BattleExtensions, snapshot.Extensions,
                    out failure);
            if (failure != null)
            {
                BattleFaultController.FailFromOff(BattleFailureSource.SaveLoadFailure, failure);
                return false;
            }

            return StartLoad(new BattleLoadFromSaveProcess(snapshot, config.PawnExtensions), config, snapshot,
                extensions);
        });

        /// <summary>Подтверждение загрузки боя — <see cref="BattleBus.ConfirmLoad"/></summary>
        internal static bool ConfirmLoad() => Transition(nameof(ConfirmLoad), () =>
        {
            if (!CheckCall(nameof(ConfirmLoad), true, BattleState.AwaitingConfirmation))
                return false;
            var config = GetConfig(nameof(ConfirmLoad));
            if (config == null)
                return false;

            var snapshot = Data.LastSnapshot;
            var failure = BattleSlotsController.FindLoadProblem(snapshot);
            Dictionary<Type, IBattleExtension> extensions = null;
            if (failure == null)
                extensions = BattleExtensionController.Restore(config.BattleExtensions, snapshot.Extensions,
                    out failure);
            if (failure != null)
            {
                BattleFaultController.Fail(BattleFailureSource.SaveLoadFailure, failure, null);
                return false;
            }

            return StartLoad(new BattleLoadFromSaveProcess(snapshot, config.PawnExtensions), config, snapshot,
                extensions);
        });

        /// <summary>Завершение исходом — <see cref="BattleBus.Finish"/></summary>
        /// <param name="winnerSide">Номер стороны-победителя</param>
        internal static bool Finish(int winnerSide) => Request(nameof(Finish), () =>
            CheckCall(nameof(Finish), false, BattleState.Battle) && BattleOutcomeController.Request(winnerSide));

        /// <summary>Изгнание пешки — <see cref="BattleBus.Exile"/></summary>
        /// <param name="pawn">Пешка</param>
        internal static bool Exile(BasePawn pawn) => Request(nameof(Exile), () =>
            CheckCall(nameof(Exile), false, BattleState.Battle) && BattleExileController.Request(pawn));

        /// <summary>Сохранение итога — <see cref="BattleBus.Save"/></summary>
        internal static bool Save() => Transition(nameof(Save), () =>
        {
            if (!CheckCall(nameof(Save), false, BattleState.EndGame))
                return false;
            var final = Data.LastSnapshot;
            if (final == null || final.State != BattleState.EndGame)
            {
                final = BattleSnapshotController.CaptureOnIdle(BattleState.EndGame, Data.Winner);
                if (final != null)
                    BattleSnapshotController.Accept(final);
            }

            if (final == null || final.State != BattleState.EndGame)
                return Refuse(nameof(Save), "нет согласованного снимка «конца игры» и собрать его сейчас нельзя " +
                                            "(ImpactWave занят или снимок отказал) — перенос невозможен");

            var process = new BattleTransferProcess(final, Data.Winner);
            if (!BattleStateMachine.EnterSaving(process))
                return false;
            BattleStateMachine.RunProcess(process);
            return true;
        });

        /// <summary>Откат без переноса — <see cref="BattleBus.Rollback"/></summary>
        internal static bool Rollback() => Transition(nameof(Rollback), () =>
        {
            if (!CheckCall(nameof(Rollback), false, BattleState.EndGame))
                return false;
            BattleStateMachine.EnterOff(false);
            return true;
        });

        /// <summary>Перевод в «Отказ» дочерней системой — <see cref="BattleBus.Fault"/></summary>
        /// <param name="text">Текст причины</param>
        /// <param name="exception">Исключение; null — нет</param>
        internal static bool Fault(string text, Exception exception) => CheckEntry(nameof(Fault), false)
            && BattleFaultController.Fail(BattleFailureSource.ChildSystem, text, exception);

        /// <summary>Регистрация поставщика хода — <see cref="BattleBus.RegisterTurnStateProvider"/></summary>
        /// <param name="provider">Поставщик состояния хода</param>
        internal static bool RegisterTurnStateProvider(ITurnStateProvider provider) =>
            Guard(nameof(RegisterTurnStateProvider), false, () => BattleSlotsController.RegisterProvider(provider));

        /// <summary>Регистрация адаптера участника — <see cref="BattleBus.RegisterParticipantAdapter"/></summary>
        /// <param name="adapter">Адаптер участника</param>
        internal static bool RegisterParticipantAdapter(IBattleParticipantAdapter adapter) =>
            Guard(nameof(RegisterParticipantAdapter), false, () => BattleSlotsController.RegisterAdapter(adapter));

        /// <summary>
        /// Регистрация поставщика носителя Наблюдателя — <see cref="BattleBus.RegisterObserverCarrierProvider"/>
        /// </summary>
        /// <param name="provider">Поставщик носителя</param>
        internal static bool RegisterObserverCarrierProvider(IObserverCarrierProvider provider) =>
            Guard(nameof(RegisterObserverCarrierProvider), false,
                () => BattleObserverController.RegisterProvider(provider));

        /// <summary>Корень от Наблюдателя — <see cref="BattleBus.PlaceObserverRoot"/></summary>
        /// <remarks>
        /// Вне шага боя: волна, начатая операцией, идёт как любая волна вне боя — правила входа в операции боя для её
        /// логик те же, что у прочих волн. Исключение постановки — «Отказ», ответ пуст
        /// </remarks>
        internal static RootView PlaceObserverRoot(ILogicCarrier executor, string callKind,
            IReadOnlyList<BasePawn> targets, object executorData, Action<ImpactRootLog> onComplete)
        {
            if (!CheckEntry(nameof(PlaceObserverRoot), false)
                || !CheckCall(nameof(PlaceObserverRoot), false, BattleState.Battle))
                return null;

            try
            {
                return BattleObserverController.PlaceRoot(executor, callKind, targets, executorData, onComplete);
            }
            catch (Exception exception)
            {
                BattleFaultController.Fail(BattleFailureSource.BattleException,
                    $"операция боя {nameof(PlaceObserverRoot)} прервана исключением", exception);
                return null;
            }
        }

        /// <summary>Корень от Наблюдателя без адресата — с проверками входа; исключение внутри — «Отказ»</summary>
        /// <param name="executor">Носитель вызывающей системы на Наблюдателе</param>
        /// <param name="callKind">Вид обращения</param>
        /// <param name="executorData">Данные исполнителя; null — без записи</param>
        /// <param name="onComplete">Продолжение вызвавшего; может отсутствовать</param>
        internal static RootView PlaceObserverSelfRoot(ILogicCarrier executor, string callKind, object executorData,
            Action<ImpactRootLog> onComplete)
        {
            if (!CheckEntry(nameof(PlaceObserverSelfRoot), false)
                || !CheckCall(nameof(PlaceObserverSelfRoot), false, BattleState.Battle))
                return null;

            try
            {
                return BattleObserverController.PlaceSelfRoot(executor, callKind, executorData, onComplete);
            }
            catch (Exception exception)
            {
                BattleFaultController.Fail(BattleFailureSource.BattleException,
                    $"операция боя {nameof(PlaceObserverSelfRoot)} прервана исключением", exception);
                return null;
            }
        }

        /// <summary>
        /// Вход в «загрузку» и запуск процесса после всех проверок вызова. Битый снимок и неготовые слоты проверяют
        /// вызывающие до входа: старт из строки — «Отказ» из «выключен», подтверждение — из «ожидания подтверждения»
        /// (отложенный снимок остаётся в сохранении). Ответ — процесс запущен; процесс, дошедший до конца сразу при
        /// запуске, ответа не меняет
        /// </summary>
        /// <param name="process">Процесс загрузки</param>
        /// <param name="config">Проверенные настройки боя</param>
        /// <param name="source">Загружаемый снимок; null — бой из состава</param>
        /// <param name="extensions">Расширения этого боя</param>
        private static bool StartLoad(BattleProcess process, BattleSystemBattleSettings config, BattleSnapshot source,
            IReadOnlyDictionary<Type, IBattleExtension> extensions)
        {
            if (!BattleStateMachine.EnterLoading(process, config.WatchdogSeconds, source, extensions))
                return false;

            BattleStateMachine.RunProcess(process);
            return true;
        }

        private static bool CheckCall(string operation, bool requireIdle, params BattleState[] allowed)
        {
            if (Array.IndexOf(allowed, Data.State) < 0)
                return Refuse(operation, $"бой в «{Data.State}»");
            if (requireIdle && ImpactWaveBus.IsBusy)
                return Refuse(operation, "ImpactWave занят");
            return true;
        }

        /// <summary>
        /// Вход операции: из рассылки событий боя — отказ; изнутри шага боя (чужой код, вызванный боем) — отказ,
        /// кроме заявок
        /// </summary>
        private static bool CheckEntry(string operation, bool isRequest)
        {
            if (BattleBus.IsNotifying)
                return Refuse(operation, "вызов из рассылки событий боя");
            if (BattleStateMachine.InStep && !isRequest)
                return Refuse(operation, "вызов изнутри шага боя — из кода, который бой вызвал сам");
            return true;
        }

        private static BattleSystemBattleSettings GetConfig(string operation)
        {
            var config = BattleConfigController.Get();
            if (config == null)
                Refuse(operation, "настройки боя недопустимы");
            return config;
        }

        private static bool Refuse(string operation, string problem)
        {
            BattleTools.Error($"Операция боя {operation} отклонена: {problem}.");
            return false;
        }

        /// <summary>Операция с переходом этапа: шагом боя; принята, если бой после шага не в «Отказе»</summary>
        private static bool Transition(string operation, Func<bool> body) =>
            Guard(operation, false, body) && Data.State != BattleState.Faulted;

        /// <summary>
        /// Заявка (исход, изгнание): шагом боя; принятая — ставит проход простоя сигналом (ImpactWave свободен —
        /// после шага, занят — его оповещение о простое придёт само)
        /// </summary>
        private static bool Request(string operation, Func<bool> body) => Guard(operation, true, () =>
        {
            if (!body())
                return false;
            if (!ImpactWaveBus.IsBusy)
                BattleStateMachine.Signal(BattleIdleController.Run);
            return true;
        }) && Data.State != BattleState.Faulted;

        /// <summary>
        /// Проверка входа и тело операции шагом боя; исключение тела — «Отказ». При поднятом признаке превью — отказ:
        /// операция изменила бы бой по-настоящему. Перевод в «Отказ» и корни от Наблюдателя идут мимо: сбой превью — сбой
        /// боя, а корень в это время — тоже превью
        /// </summary>
        private static bool Guard(string operation, bool isRequest, Func<bool> body)
        {
            if (!CheckEntry(operation, isRequest))
                return false;
            if (ImpactWaveBus.IsPreview)
                return Refuse(operation, "поднят признак превью");

            try
            {
                return BattleStateMachine.Step(body);
            }
            catch (Exception exception)
            {
                BattleFaultController.Fail(BattleFailureSource.BattleException,
                    $"операция боя {operation} прервана исключением", exception);
                return false;
            }
        }
    }
}
