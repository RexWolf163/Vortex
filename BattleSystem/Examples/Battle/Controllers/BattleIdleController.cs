using System;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Examples.Battle.Model;
using Vortex.BattleSystem.Examples.Battle.Model.Enums;
using Vortex.BattleSystem.Examples.Pawn.Controllers;
using Vortex.BattleSystem.Examples.Pawn.Model.Enums;
using Vortex.Core.ImpactWaveSystem.Bus;

namespace Vortex.BattleSystem.Examples.Battle.Controllers
{
    /// <summary>
    /// Обработка простоя ImpactWave в «бою» и «конце игры»: событие простоя, заявки изгнания и исхода (только в «бою»),
    /// пересчёт положения готовых пешек, проверка исхода (только в «бою»), снимок. Решения — у узлов областей; здесь
    /// порядок.
    /// </summary>
    /// <remarks>
    /// Событие простоя — первым: исключение подписчика или занятый им ImpactWave прекращают проход, пока бой ещё ничего
    /// не принял; заявки остаются до следующего прохода. Исключение подписчика изгнания прекращает проход сразу после
    /// рассылки: ни исхода, ни снимка до «Отказа» нет.
    /// При поднятом признаке превью прохода нет: он начинается по опусканию признака. Подписчик поднял признак посреди
    /// прохода — остаток прохода ждёт опускания.
    /// Вызывается только сигналом машины — шагом боя: по оповещению о простое, по опусканию признака превью и после
    /// принятой заявки исхода или изгнания при свободном ImpactWave. Простой, пришедший во время шага, ставится
    /// следующим сигналом, поэтому заявки, поданные из чужого кода во время прохода, применит следующий проход. Сигнал
    /// перечитывает простой:
    /// ImpactWave снова занят — прохода нет. Внешние сигналы (выход игры в «выключено», сбой) ждут конца шага;
    /// внутри прохода этап меняет только сама обработка. Снимок собирается без записи и принимается, только если
    /// этап не сменился; если в этом проходе переход в «конец игры» уже принял свой снимок, снимок не собирается
    /// повторно — положения пешек в нём нет, пересчёт его не меняет. Исключение — «Отказ».
    /// </remarks>
    internal static class BattleIdleController
    {
        /// <summary>Простой для боя: ImpactWave свободен, а признак превью опущен</summary>
        internal static bool IsIdle => !ImpactWaveBus.IsBusy && !ImpactWaveBus.IsPreview;

        /// <summary>Обработать простой, если он наступил, а бой в «бою» или «конце игры»</summary>
        internal static void Run()
        {
            if (!IsIdle || !IsActive())
                return;

            try
            {
                RunPass();
            }
            catch (Exception exception)
            {
                BattleFaultController.Fail(BattleFailureSource.BattleException,
                    "обработка простоя боя прервана исключением", exception);
            }
        }

        /// <summary>
        /// Пересчитать положение готовых пешек по номерам; перед каждой пешкой — занятость ImpactWave и условие
        /// остановки, после последней — снова занятость
        /// </summary>
        /// <param name="stop">Условие остановки вызывающего; проверяется после каждого пересчёта</param>
        /// <returns>Пересчитаны все на простое: true; ImpactWave занят или остановка — false</returns>
        internal static bool RecalculatePositions(Func<bool> stop)
        {
            var all = BattleController.Data.Index.All;
            for (var i = 0; i < all.Count; i++)
            {
                if (ImpactWaveBus.IsBusy)
                    return false;
                var pawn = all[i].Pawn;
                if (pawn.Lifecycle == PawnLifecycle.Ready)
                    pawn.RecalculatePosition();
                if (stop())
                    return false;
            }

            return !ImpactWaveBus.IsBusy;
        }

        private static void RunPass()
        {
            var data = BattleController.Data;
            var snapshotTaken = false;
            if (data.State == BattleState.Battle)
            {
                // Подписчик изгнания тоже мог поднять признак: остаток прохода ждёт опускания
                if (!AnnounceIdle() || !BattleExileController.ApplyPending() || ImpactWaveBus.IsPreview)
                    return;

                var requested = BattleOutcomeController.PendingWinner();
                if (requested != BattleData.NoWinner)
                {
                    BattleStateMachine.EnterEndGame(requested);
                    if (data.State != BattleState.EndGame)
                        return;
                    snapshotTaken = data.LastSnapshot?.State == BattleState.EndGame;
                }
            }

            if (!RecalculatePositions(() => !IsActive() || ImpactWaveBus.IsPreview))
                return;

            if (data.State == BattleState.Battle)
            {
                var winner = BattleOutcomeController.CheckFallen();
                if (winner != BattleData.NoWinner)
                {
                    BattleStateMachine.EnterEndGame(winner);
                    return;
                }
            }

            if (snapshotTaken)
                return;

            var state = data.State;
            var snapshot = BattleSnapshotController.Capture(state, data.Winner);
            if (snapshot != null && data.State == state)
                BattleSnapshotController.Accept(snapshot);
        }

        /// <summary>Объявить простой до того, как бой что-либо принял</summary>
        /// <returns>
        /// Проход продолжать; нет — подписчик бросил исключение («Отказ»), занял ImpactWave или поднял признак превью
        /// </returns>
        private static bool AnnounceIdle()
        {
            var exception = BattleBus.NotifyIdle();
            if (exception == null)
                return IsIdle;

            BattleFaultController.Fail(BattleFailureSource.BattleException, "подписчик простоя боя бросил исключение",
                exception);
            return false;
        }

        private static bool IsActive()
        {
            var state = BattleController.Data.State;
            return state == BattleState.Battle || state == BattleState.EndGame;
        }
    }
}
