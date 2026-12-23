using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Vortex.BattleSystem.Examples.Battle.Abstractions;
using Vortex.BattleSystem.Examples.Battle.Controllers;
using Vortex.BattleSystem.Examples.Battle.Model;
using Vortex.BattleSystem.Examples.Battle.Model.Enums;
using Vortex.BattleSystem.Examples.Pawn.Controllers;
using Vortex.BattleSystem.Examples.Pawn.Model;

namespace Vortex.BattleSystem.Examples.Battle.Processes
{
    /// <summary>
    /// Загрузка боя из снимка: первым шагом — Наблюдатель заново (в снимке его нет); затем по записям в порядке
    /// номеров пешка создаётся из сохранённого состояния, получает участника у адаптера (не найден — переноса этой
    /// пешке не будет), встаёт в индекс с сохранённым изгнанием и готовится; мягкий отказ — «Отказ». В конце — запуск
    /// бросков, состояние хода поставщику, этап и победитель из снимка, снимок — загруженный. Проверки
    /// адаптера и поставщика хода — до запуска. Один экземпляр — один запуск.
    /// </summary>
    internal sealed class BattleLoadFromSaveProcess : BattleProcess
    {
        private readonly IReadOnlyList<IPawnExtension> _pawnExtensions;

        /// <summary>Загрузка из снимка</summary>
        /// <param name="snapshot">Проверенный снимок со слотами, готовыми к нему</param>
        /// <param name="pawnExtensions">Проверенный список расширений пешки</param>
        internal BattleLoadFromSaveProcess(BattleSnapshot snapshot, IReadOnlyList<IPawnExtension> pawnExtensions)
            : base(BattleProcessKind.LoadFromSave, "Battle: load from save", FailProcess)
        {
            Snapshot = snapshot;
            _pawnExtensions = pawnExtensions;
        }

        /// <summary>Загружаемый снимок</summary>
        internal BattleSnapshot Snapshot { get; }

        /// <summary>Наблюдатель, сборка поля и ростера, затем завершение загрузки</summary>
        /// <param name="cancellationToken">Отмена загрузчиком</param>
        protected override async UniTask RunStepsAsync(CancellationToken cancellationToken)
        {
            var entries = Snapshot.Entries;
            Data.Size = entries.Count;
            Data.Progress = 0;
            if (!await WaitIdleAndFrameAsync(cancellationToken)
                || !BattleStateMachine.Step(BattleObserverController.Create)
                || !await WaitIdleAndFrameAsync(cancellationToken))
                return;

            for (var i = 0; i < entries.Count; i++)
            {
                Data.Progress++;
                var entry = entries[i];
                if (!BattleStateMachine.Step(() => Load(entry)) || !await WaitIdleAndFrameAsync(cancellationToken))
                    return;
            }

            BattleStateMachine.Step(Complete);
        }

        /// <summary>Запуск бросков, состояние хода поставщику, завершение загрузки — одним шагом боя</summary>
        private void Complete()
        {
            BattleRollController.StartLoaded(Snapshot);
            BattleSlotsController.Provider?.RestoreState(Snapshot.TurnState);
            if (!IsPaused)
                BattleStateMachine.CompleteLoading(this, Snapshot.Winner, Snapshot);
        }

        /// <returns>Запись загружена: true; «Отказ» или процесс остановлен — false</returns>
        private bool Load(BattleSnapshotEntry entry)
        {
            var pawn = PawnCreationController.CreateFromSave(entry.PawnState, _pawnExtensions);
            if (IsPaused)
                return false;
            if (pawn == null)
                return FailLoad($"пешка №{entry.Number} не загрузилась");

            IBattleParticipant participant = null;
            if (!string.IsNullOrEmpty(entry.Guid))
            {
                var found = BattleSlotsController.Adapter.TryFind(entry.Guid, out participant);
                if (IsPaused)
                    return false;
                if (found && participant == null)
                {
                    Fail($"адаптер участника вернул «найден» без участника для guid «{entry.Guid}»", null);
                    return false;
                }

                if (!found)
                    BattleTools.Warning(
                        $"Участник «{entry.Guid}» не найден — переноса пешке №{entry.Number} не будет.");
            }

            BattleController.Data.Index.AddEntry(pawn, entry.Side, entry.Guid, participant, entry.IsExiled);
            BattleRoster.Instance.Rebuild();
            var prepared = pawn.PrepareLoad();
            if (IsPaused)
                return false;
            return prepared || FailLoad($"пешка №{entry.Number} не подготовилась");
        }

        private static bool FailLoad(string text)
        {
            BattleFaultController.Fail(BattleFailureSource.SaveLoadFailure, $"загрузка боя из снимка: {text}", null);
            return false;
        }

        private static void FailProcess(string text, Exception exception) =>
            BattleFaultController.Fail(BattleFailureSource.BattleException, text, exception);
    }
}
