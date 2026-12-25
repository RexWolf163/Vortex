using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.Battle.Abstractions;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Examples.Battle.Model.Enums;
using Vortex.BattleSystem.Examples.Battle.Turns;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.TurnFlow.Model.Enums;
using Vortex.BattleSystem.Examples.TurnFlow.Save;

namespace Vortex.BattleSystem.Examples.TurnFlow.Controllers
{
    /// <summary>
    /// Обработчик ходов шины боя: текущий ход, заявка конца хода и прогноз следующих ходов. Живёт всю сессию, не объект
    /// сцены.
    /// </summary>
    /// <remarks>
    /// Ход виден, пока бой в «бою» и событие начала по нему поднято: в «управлении» (кроме восстановленного хода, чьё
    /// событие ещё не поднято) и в «конце». Иначе — «хода нет».
    /// </remarks>
    internal sealed class TurnFlowHandler : ITurnFlowHandler
    {
        /// <inheritdoc />
        public TurnKey Key => IsVisible ? TurnFlowController.Data.Key : null;

        /// <inheritdoc />
        public ExamplePawn Pawn =>IsVisible ? TurnFlowController.Data.Mover.Pawn : null;

        /// <inheritdoc />
        public int Side => IsVisible ? TurnFlowController.Data.Mover.Side : -1;

        /// <inheritdoc />
        public TurnKind Kind => IsVisible ? TurnFlowController.Data.Kind : TurnKind.None;

        /// <inheritdoc />
        public bool IsEnding => IsVisible &&
                                (TurnFlowController.Data.IsEndRequested ||
                                 TurnFlowController.Data.Phase == TurnPhase.End);

        /// <inheritdoc />
        public bool EndTurn(TurnKey key) => TurnFlowController.EndTurn(key);

        /// <inheritdoc />
        public IReadOnlyList<ExamplePawn> GetForecast(int count)
        {
            if (count < 0)
                throw new ArgumentOutOfRangeException(nameof(count), count, "Прогноз ходов: число ходов меньше 0.");
            return BattleBus.Data.State == BattleState.Battle
                ? TurnQueueSelector.Forecast(BattleBus.Data.Index, TurnFlowController.Data, BattleBus.CountdownFormula,
                    count)
                : new ExamplePawn[0];
        }

        private static bool IsVisible
        {
            get
            {
                var data = TurnFlowController.Data;
                return BattleBus.Data.State == BattleState.Battle &&
                       ((data.Phase == TurnPhase.Control && !data.IsResumePending) || data.Phase == TurnPhase.End);
            }
        }
    }

    /// <summary>
    /// Поставщик состояния хода для снимка боя. Вызывает бой: исключения не перехватываются — бой уходит в «Отказ».
    /// Восстановление — второй писатель модели хода: только в «загрузке», после сброса при выходе из «выключен».
    /// </summary>
    internal sealed class TurnStateProvider : ITurnStateProvider
    {
        /// <inheritdoc />
        public string CaptureState() => TurnFlowSnapshotCodec.Write(TurnFlowController.Data);

        /// <inheritdoc />
        public void RestoreState(string state)
        {
            if (string.IsNullOrEmpty(state))
            {
                TurnFlowController.Data.SetOff();
                return;
            }

            TurnFlowSnapshotCodec.Read(state, BattleBus.Data.Index, out var isCountdownSet, out var mover,
                out var pending);
            TurnFlowController.Data.SetRestored(isCountdownSet, mover, pending);
        }
    }
}
