using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Vortex.BattleSystem.Examples.Battle.Controllers;
using Vortex.BattleSystem.Examples.Battle.Model;
using Vortex.BattleSystem.Examples.Battle.Model.Enums;

namespace Vortex.BattleSystem.Examples.Battle.Processes
{
    /// <summary>
    /// Перенос итога боя в участников: по пешке за кадр участник записи получает её состояние из итогового снимка и
    /// то, победила ли его сторона. Записи без участника пропускаются. В конце — выход боя в «выключен». Один
    /// экземпляр — один запуск.
    /// </summary>
    internal sealed class BattleTransferProcess : BattleProcess
    {
        private readonly BattleSnapshot _final;
        private readonly int _winner;

        /// <summary>Перенос итога</summary>
        /// <param name="final">Итоговый снимок «конца игры»</param>
        /// <param name="winner">Номер стороны-победителя</param>
        internal BattleTransferProcess(BattleSnapshot final, int winner)
            : base(BattleProcessKind.Transfer, "Battle: transfer", FailProcess)
        {
            _final = final;
            _winner = winner;
        }

        /// <summary>Перенос по записям, затем выход в «выключен»</summary>
        /// <param name="cancellationToken">Отмена загрузчиком</param>
        protected override async UniTask RunStepsAsync(CancellationToken cancellationToken)
        {
            var all = BattleController.Data.Index.All;
            Data.Size = all.Count;
            Data.Progress = 0;
            for (var i = 0; i < all.Count; i++)
            {
                if (!await WaitFrameAsync(cancellationToken))
                    return;

                Data.Progress++;
                var entry = all[i];
                var state = _final.Entries[i].PawnState;
                BattleStateMachine.Step(() => entry.Participant?.AcceptTransfer(state, entry.Side == _winner));
                if (IsPaused)
                    return;
            }

            BattleStateMachine.Step(() => BattleStateMachine.CompleteSaving(this));
        }

        private static void FailProcess(string text, Exception exception) =>
            BattleFaultController.Fail(BattleFailureSource.BattleException, text, exception);
    }
}
