using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using Vortex.BattleSystem.Examples.AbilityLogics.Bus;
using Vortex.BattleSystem.Examples.AI.Bus;
using Vortex.BattleSystem.Examples.AI.Model;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Examples.Battle.Turns;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Traits.Controllers;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Sdk.Core.GameCore;

namespace Vortex.BattleSystem.Examples.AI.Controllers
{
    /// <summary>
    /// Ход ИИ: ждёт предрасчёты и паузу, спрашивает решение, запускает способность или завершает ход. Единственный, кто
    /// действует за пешки сторон под ИИ.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Шаг начинает только пересчёт предрасчётов. Новый пересчёт посреди шага прежний шаг срывает.</item>
    /// <item>Всё от паузы до запуска идёт на кадрах, вне рассылок. Исключение там уводит бой в «Отказ».</item>
    /// <item>Готовое решение ждёт, пока свободен замок ожидания (<see cref="AiBus.WaitLock"/>).</item>
    /// <item>Конец хода и выход из «боя» шаг срывают: его решение не применится.</item>
    /// <item>На время каждой пробы поднят признак превью: операции боя, вызванные снаружи (победа, изгнание), в эти
    /// кадры отклоняются — повторить их, когда признак опущен.</item>
    /// </list>
    /// </remarks>
    internal static class AiTurnController
    {
        /// <summary>Ход под ИИ; null — сейчас ИИ не ходит</summary>
        private static AiTurn _turn;

        /// <summary>Начало хода; после загрузки посреди хода приходит снова</summary>
        /// <exception cref="InvalidOperationException">В настройках боя нет настроек ИИ</exception>
        internal static void Start()
        {
            Drop();
            var turn = BattleBus.CurrentTurn;
            if (turn.Kind == TurnKind.Control && AiChoiceController.GetSettings().IsControlled(turn.Side))
                _turn = new AiTurn(turn.Pawn, turn.Key);
        }

        /// <summary>Предрасчёты пешки готовы: если ходит она и под ИИ — выдержать паузу и действовать</summary>
        /// <param name="pawn">Чьи предрасчёты</param>
        internal static void Continue(ExamplePawn pawn)
        {
            var turn = _turn;
            if (turn == null || !ReferenceEquals(turn.Pawn, pawn))
                return;

            StopStep(turn);
            var step = new CancellationTokenSource();
            turn.Step = step;
            turn.Pause = new GameTimer(AiChoiceController.GetSettings().PauseSeconds,
                () => Act(turn, step.Token).Forget());
        }

        /// <summary>Ход кончился или сорван: ожидания снять, решение не применять</summary>
        internal static void Drop()
        {
            if (_turn == null)
                return;
            StopStep(_turn);
            _turn = null;
        }

        private static void StopStep(AiTurn turn)
        {
            turn.Pause?.Dispose();
            turn.Pause = null;
            turn.Step?.Cancel();
            turn.Step?.Dispose();
            turn.Step = null;
        }

        private static async UniTaskVoid Act(AiTurn turn, CancellationToken token)
        {
            try
            {
                await AiTrialController.WaitReady(token);
                if (!IsChoosing(turn) || !IsActual(turn.Pawn))
                    return;
                var decision = await AiChoiceController.GetAi(turn.Pawn).Decide(CreateSituation(turn.Pawn, token));
                do
                    await AiTrialController.WaitReady(token);
                while (AiBus.WaitLock.IsLocked);
                if (IsChoosing(turn) && IsActual(turn.Pawn))
                    Apply(turn, decision);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested || !IsActual(turn.Pawn))
            {
                // Ход сорван, или предрасчёты устарели: следующий шаг начнёт новый пересчёт
            }
            catch (Exception exception)
            {
                AiTools.Fault($"Ход ИИ, пешка {turn.Pawn}.", exception);
            }
        }

        private static AiSituation CreateSituation(ExamplePawn pawn, CancellationToken token)
        {
            var side = BattleBus.CurrentTurn.Side;
            return new AiSituation(pawn, AbilityLogicsBus.GetForecasts(pawn), GetPresent(side), GetPresent(1 - side),
                (forecast, targets) => AiTrialController.Run(forecast, targets, token));
        }

        private static IReadOnlyList<ExamplePawn> GetPresent(int side) => BattleBus.Data.Index.GetSide(side)
            .Where(entry => !entry.IsExiled).Select(entry => entry.Pawn).ToList();

        /// <summary>
        /// Применить решение. Запуск, который предрасчёт и проба разрешили, а бой отклонил или оборвал до первого шага, —
        /// ошибка в лог и конец хода: события пересчёта после такого запуска не будет
        /// </summary>
        private static void Apply(AiTurn turn, AiDecision decision)
        {
            if (decision.Ability == null)
            {
                AiTools.Info($"{turn.Pawn}: ход закончен — {decision.EndReason}.");
                EndTurn(turn);
                return;
            }

            var targets = decision.Targets.Count == 0 ? "без выбора цели" : string.Join(", ", decision.Targets);
            AiTools.Info($"{turn.Pawn}: {decision.Ability} — {targets}.");
            var launch = decision.Ability.LaunchAbility(decision.Targets, decision.Targets);
            if (launch.Outcome != LaunchOutcome.Rejected && launch.Outcome != LaunchOutcome.Aborted)
                return;

            AiTools.Error($"{turn.Pawn}: запуск {decision.Ability} ({targets}) не состоялся — {launch.Outcome}, причина " +
                          $"«{launch.ReasonKey}». Проба его разрешала; ход закончен.");
            if (IsChoosing(turn))
                EndTurn(turn);
        }

        private static void EndTurn(AiTurn turn)
        {
            if (!BattleBus.EndTurn(turn.Key))
                throw new InvalidOperationException($"{turn.Pawn}: заявка конца хода отклонена, причина — в логе.");
        }

        /// <summary>Идёт тот же ход, и он не завершается</summary>
        private static bool IsChoosing(AiTurn turn) =>
            ReferenceEquals(BattleBus.CurrentTurn.Key, turn.Key) && !BattleBus.CurrentTurn.IsEnding;

        /// <summary>Предрасчёты пешки не устарели; способностей нет — тоже</summary>
        private static bool IsActual(ExamplePawn pawn) =>
            AbilityLogicsBus.GetForecasts(pawn).All(forecast => forecast.IsActual);
    }
}
