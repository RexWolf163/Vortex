using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Examples.Battle.Model;
using Vortex.BattleSystem.Examples.Battle.Model.Enums;
using Vortex.BattleSystem.Examples.Battle.Turns;
using Vortex.BattleSystem.Examples.Pawn.Controllers;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Pawn.Model.Enums;
using Vortex.BattleSystem.Examples.TurnFlow.Carriers;
using Vortex.BattleSystem.Examples.TurnFlow.Logics;
using Vortex.BattleSystem.Examples.TurnFlow.Model;
using Vortex.BattleSystem.Examples.TurnFlow.Model.Enums;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.Core.ImpactWaveSystem.Bus;
using Vortex.Core.ImpactWaveSystem.Model;
using Vortex.Core.ImpactWaveSystem.Model.Enums;
using Vortex.Core.LoggerSystem.Bus;
using Vortex.Core.LoggerSystem.Model;

namespace Vortex.BattleSystem.Examples.TurnFlow.Controllers
{
    /// <summary>
    /// Контроллер очереди ходов: шаг на кадре после простоя ImpactWave, волны хода от Наблюдателя и их продолжения,
    /// заявка конца хода, оживление, реакция на смену этапа боя. Пишет состояние хода в бою; кроме него модель пишет
    /// только восстановление из сохранения в «загрузке» — после сброса при выходе из «выключен» (порядок держит бой).
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Шаг ставит одну волну: первая расстановка → расстановка оживлённых → конец хода (ходящая пала, изгнана или
    /// принята заявка) → событие начала восстановленного хода → выбор (сдвиг времени или начало хода).</item>
    /// <item>Шаг идёт на первом кадре после простоя. На этом держатся подсистемы, которым нужен ImpactWave после шага:
    /// предрасчёт способностей ждёт второй свободный кадр подряд. Сдвинуть шаг позже — предрасчёт займёт ImpactWave
    /// первым, и шаг отложится до конца его волн.</item>
    /// <item>Фаза шага — <c>Update</c>. На входе в «бой» до первого шага, в <c>PreUpdate</c> того же кадра, общая служба
    /// баффов сверяет характеристики пешек и ставит их пересчёт. Перенести шаг в <c>PreUpdate</c> или раньше — первые
    /// отсчёты молча пойдут по прежней скорости.</item>
    /// <item>При поднятом признаке превью шага нет: его волна стала бы превью. Признак опущен — шаг на следующем
    /// кадре.</item>
    /// <item>Переходы «начало → управление/пропуск» и «конец → нет хода» и события хода — в продолжениях своих волн,
    /// до простоя: на простое фаза только «нет хода» или «управление». Пропуск ставит волну конца из продолжения
    /// начала.</item>
    /// <item>Свои входы (шаг, продолжения, заявка) — перехват наверху: исключение уводит бой в «Отказ», пока бой в
    /// «бою». Вызовы боя (смена этапа, смена положения пешки) — без перехвата.</item>
    /// <item>Выход боя из «боя» закрывает ход сразу, в том числе посреди своей рассылки; события конца нет.</item>
    /// </list>
    /// </remarks>
    internal static class TurnFlowController
    {
        private const string Source = "BattleSystem.Examples.TurnFlow";

        private static readonly List<ExamplePawn> Subscribed = new();
        private static readonly List<BattlePawnEntry> Targets = new();

        private static object _ownerKey;
        private static CancellationTokenSource _battleCts;
        private static bool _stepPlanned;

        /// <summary>Состояние очереди ходов сессии</summary>
        internal static TurnFlowData Data { get; } = new();

        /// <summary>Поставщик носителя очереди ходов на Наблюдателе</summary>
        internal static TurnFlowCarrierProvider CarrierProvider { get; private set; } = new();

        /// <summary>Ключ владельца для подъёма событий хода; выдан при регистрации обработчика</summary>
        internal static void SetOwnerKey(object ownerKey) => _ownerKey = ownerKey;

        /// <summary>Сброс на старте сессии: всё состояние, отмена запланированного шага</summary>
        internal static void ResetSession()
        {
            CancelBattle();
            Subscribed.Clear();
            Targets.Clear();
            _ownerKey = null;
            Data.SetOff();
            CarrierProvider = new TurnFlowCarrierProvider();
        }

        /// <summary>Смена этапа боя — вызов боя из его рассылки: только запись и план шага, без операций боя</summary>
        /// <param name="previous">Прежний этап</param>
        /// <param name="next">Новый этап</param>
        internal static void OnStateChanged(BattleState previous, BattleState next)
        {
            if (previous == BattleState.Off)
                Data.SetOff();
            if (previous == BattleState.Battle)
            {
                CancelBattle();
                UnsubscribePawns();
                Data.SetLeftBattle();
            }

            if (next == BattleState.Off)
            {
                CancelBattle();
                UnsubscribePawns();
                Data.SetOff();
            }
            else if (next == BattleState.Battle)
            {
                _battleCts = new CancellationTokenSource();
                SubscribePawns();
                RequestStep();
            }
        }

        /// <summary>Занятость ImpactWave сменилась: на простое в «бою» — шаг на следующем кадре</summary>
        internal static void OnBusyChanged()
        {
            if (!ImpactWaveBus.IsBusy && BattleBus.Data.State == BattleState.Battle)
                RequestStep();
        }

        /// <summary>
        /// Признак превью сменился: опущен — шаг, который он отложил, на следующем кадре. Опускание удалило корни —
        /// ImpactWave к этому кадру может быть ещё занят, тогда шаг поставит простой
        /// </summary>
        internal static void OnPreviewChanged()
        {
            if (!ImpactWaveBus.IsPreview)
                RequestStep();
        }

        /// <summary>Запланировать шаг на следующем кадре — один раз, пока он не выполнен; вне «боя» — ничего</summary>
        internal static void RequestStep()
        {
            if (_stepPlanned || _battleCts == null)
                return;
            _stepPlanned = true;
            RunStepNextFrame(_battleCts.Token).Forget();
        }

        /// <summary>
        /// Заявка конца хода: проверка и ответ сразу; при свободном ImpactWave — шаг на следующем кадре. Отказ — ошибка
        /// в лог
        /// </summary>
        /// <param name="key">Ключ хода, который завершают</param>
        internal static bool EndTurn(TurnKey key)
        {
            try
            {
                if (BattleBus.Data.State != BattleState.Battle)
                    return Refuse("бой не в «бою»");
                if (ImpactWaveBus.IsPreview)
                    return Refuse("поднят признак превью");
                if (key == null)
                    return Refuse("ключ хода не задан");
                if (Data.Phase != TurnPhase.Control || Data.IsResumePending)
                    return Refuse("ход не в «управлении»");
                if (!ReferenceEquals(Data.Key, key))
                    return Refuse($"ключ от другого хода, сейчас ходит {Data.Mover.Pawn}");
                if (Data.IsEndRequested)
                    return Refuse("заявка уже принята");

                Data.SetEndRequested();
                if (!ImpactWaveBus.IsBusy)
                    RequestStep();
                return true;
            }
            catch (Exception exception)
            {
                Fault("заявка конца хода", exception);
                return false;
            }
        }

        private static async UniTaskVoid RunStepNextFrame(CancellationToken token)
        {
            if (await UniTask.NextFrame(token).SuppressCancellationThrow())
                return;
            _stepPlanned = false;
            try
            {
                Step();
            }
            catch (Exception exception)
            {
                Fault("шаг очереди ходов", exception);
            }
        }

        private static void Step()
        {
            if (BattleBus.Data.State != BattleState.Battle || ImpactWaveBus.IsBusy || ImpactWaveBus.IsPreview)
                return;
            if (Data.Phase == TurnPhase.Start || Data.Phase == TurnPhase.End)
                throw new InvalidOperationException($"Шаг на простое в фазе {Data.Phase}: волна хода не закрыла фазу.");

            var index = BattleBus.Data.Index;
            switch (TurnQueueSelector.PlanPlacement(index, Data, Targets))
            {
                case PlacementPlan.MarkOnly:
                    Data.ClearPendingCountdownSet();
                    Data.MarkCountdownSet();
                    break;
                case PlacementPlan.First:
                    Data.ClearPendingCountdownSet();
                    PlaceOnTargets(ExampleCallKinds.CountdownSet, new NewCountdownData(Formula()),
                        () => Data.MarkCountdownSet());
                    return;
                case PlacementPlan.Revived:
                    Data.ClearPendingCountdownSet();
                    PlaceOnTargets(ExampleCallKinds.CountdownSet, new NewCountdownData(Formula()), null);
                    return;
                case PlacementPlan.DropMarks:
                    Data.ClearPendingCountdownSet();
                    break;
            }

            if (Data.Phase == TurnPhase.Control)
            {
                var mover = Data.Mover;
                if (mover.IsExiled || mover.Pawn.IsDead() || Data.IsEndRequested)
                {
                    Data.SetTurnEnding();
                    PlaceTurnEnd(mover);
                    return;
                }

                if (Data.IsResumePending)
                {
                    Data.ClearResumePending();
                    RaiseStarted();
                }

                return;
            }

            switch (TurnQueueSelector.PlanAdvance(index, Targets, out var next, out var amount))
            {
                case AdvancePlan.Shift:
                    var shifted = Targets.ToArray();
                    var before = TurnQueueSelector.Countdowns(shifted);
                    PlaceOnTargets(ExampleCallKinds.TimeAdvance, new TimeAdvanceData(amount),
                        () => CheckProgress(shifted, before));
                    return;
                case AdvancePlan.Start:
                    Data.SetTurnStarted(next);
                    Targets.Add(next);
                    PlaceOnTargets(ExampleCallKinds.TurnStart, new NewCountdownData(Formula()),
                        () => OnTurnStartDone(next));
                    return;
            }
        }

        private static void OnTurnStartDone(BattlePawnEntry mover)
        {
            if (Data.Phase != TurnPhase.Start || !ReferenceEquals(Data.Mover, mover))
                throw new InvalidOperationException($"Волна начала хода завершилась в фазе {Data.Phase} или с " +
                                                    "другой ходящей: фазу начала закрывает только её продолжение.");

            if (!mover.Pawn.IsBlocked())
            {
                Data.SetControl();
                RaiseStarted();
                return;
            }

            Data.SetSkip();
            RaiseStarted();
            if (BattleBus.Data.State != BattleState.Battle || Data.Phase != TurnPhase.End ||
                !ReferenceEquals(Data.Mover, mover))
                return;
            if (ImpactWaveBus.IsPreview)
                throw new InvalidOperationException("Подписчик начала хода поднял признак превью на пропускаемом ходе: " +
                                                    "волна конца хода стала бы пробой.");
            PlaceTurnEnd(mover);
        }

        private static void OnTurnEndDone(BattlePawnEntry mover)
        {
            if (Data.Phase != TurnPhase.End || !ReferenceEquals(Data.Mover, mover))
                throw new InvalidOperationException($"Волна конца хода завершилась в фазе {Data.Phase} или с " +
                                                    "другой ходящей: фазу конца закрывает только её продолжение.");

            RaiseEnded();
            if (BattleBus.Data.State == BattleState.Battle && ReferenceEquals(Data.Mover, mover))
                Data.SetNoTurn();
        }

        private static void CheckProgress(BattlePawnEntry[] shifted, long[] before)
        {
            if (!TurnQueueSelector.HasProgressed(shifted, before))
                throw new InvalidOperationException(
                    "Сдвиг времени не изменил ни одного отсчёта: капсула сдвига не сработала.");
        }

        private static void PlaceTurnEnd(BattlePawnEntry mover)
        {
            var carrier = Carrier();
            var onComplete = Continuation(carrier, "конец хода", () => OnTurnEndDone(mover));
            var root = mover.IsExiled
                ? BattleBus.PlaceObserverSelfRoot(carrier, ExampleCallKinds.TurnEnd, new ExiledTurnEndData(mover),
                    onComplete)
                : BattleBus.PlaceObserverRoot(carrier, ExampleCallKinds.TurnEnd, new BasePawn[] { mover.Pawn }, null,
                    onComplete);
            if (root == null)
                throw new InvalidOperationException("Волна «конец хода» не поставлена.");
        }

        private static void PlaceOnTargets(string callKind, object data, Action done)
        {
            var carrier = Carrier();
            var pawns = new BasePawn[Targets.Count];
            for (var i = 0; i < pawns.Length; i++)
                pawns[i] = Targets[i].Pawn;
            Targets.Clear();
            var root = BattleBus.PlaceObserverRoot(carrier, callKind, pawns, data,
                Continuation(carrier, callKind, done));
            if (root == null)
                throw new InvalidOperationException($"Волна «{callKind}» не поставлена.");
        }

        /// <summary>
        /// Продолжение волны — свой вход: только для носителя этого боя и пока бой в «бою»; исключение — «Отказ»
        /// </summary>
        private static Action<ImpactRootLog> Continuation(TurnFlowCarrier carrier, string wave, Action done) =>
            log =>
            {
                try
                {
                    if (!ReferenceEquals(carrier, CarrierProvider.Current) ||
                        BattleBus.Data.State != BattleState.Battle)
                        return;
                    if (log.Status != RootStatus.Completed)
                        throw new InvalidOperationException($"Волна «{wave}» завершилась со статусом {log.Status}.");
                    done?.Invoke();
                }
                catch (Exception exception)
                {
                    Fault($"продолжение волны «{wave}»", exception);
                }
            };

        private static void RaiseStarted()
        {
            var exception = BattleBus.RaiseTurnStarted(_ownerKey);
            if (exception != null)
                Fault("подписчик начала хода", exception);
        }

        private static void RaiseEnded()
        {
            var exception = BattleBus.RaiseTurnEnded(_ownerKey);
            if (exception != null)
                Fault("подписчик конца хода", exception);
        }

        private static TurnFlowCarrier Carrier() =>
            CarrierProvider.Current ?? throw new InvalidOperationException("Носителя очереди ходов в этом бою нет.");

        private static CountdownFormula Formula() =>
            BattleBus.CountdownFormula ??
            throw new InvalidOperationException("Формулы отсчёта нет: настройки боя недопустимы.");

        private static void OnPositionChanged(ExamplePawn pawn, PawnPosition previous, PawnPosition next)
        {
            if (BattleBus.Data.State != BattleState.Battle)
                return;
            var entry = BattleBus.Data.Index.GetByPawn(pawn);
            if (!TurnQueueSelector.ShouldMarkRevived(previous, next, entry, Data))
                return;
            Data.AddPendingCountdownSet(entry);
            RequestStep();
        }

        /// <summary>
        /// Изгнание применено — вызов боя из его рассылки: только план шага (ходящую изгнали — ход закроется на шаге)
        /// </summary>
        /// <param name="pawn">Изгнанная пешка</param>
        internal static void OnExiled(BasePawn pawn) => RequestStep();

        private static void SubscribePawns()
        {
            UnsubscribePawns();
            foreach (var entry in BattleBus.Data.Index.All)
            {
                entry.Pawn.OnPositionChanged -= OnPositionChanged;
                entry.Pawn.OnPositionChanged += OnPositionChanged;
                Subscribed.Add(entry.Pawn);
            }
        }

        private static void UnsubscribePawns()
        {
            foreach (var pawn in Subscribed)
                pawn.OnPositionChanged -= OnPositionChanged;
            Subscribed.Clear();
        }

        private static void CancelBattle()
        {
            _battleCts?.Cancel();
            _battleCts?.Dispose();
            _battleCts = null;
            _stepPlanned = false;
        }

        private static bool Refuse(string reason)
        {
            Log.Print(LogLevel.Error, $"Заявка конца хода отклонена: {reason}.", Source);
            return false;
        }

        /// <summary>
        /// Исключение своего входа: «Отказ», пока бой в «бою»; иначе — ошибка в лог (исход не затирается)
        /// </summary>
        private static void Fault(string where, Exception exception)
        {
            if (BattleBus.Data.State == BattleState.Battle && BattleBus.Fault($"очередь ходов: {where}", exception))
                return;
            Log.Print(LogLevel.Error, $"Очередь ходов: {where} — {exception}", Source);
        }
    }
}
