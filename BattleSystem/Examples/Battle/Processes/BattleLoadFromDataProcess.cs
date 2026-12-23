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
    /// Загрузка боя из состава: первым шагом — запуск бросков и Наблюдатель с носителями поставщиков; затем пешки
    /// рождаются по одной — участники стороны 0, затем стороны 1; повтор guid и мягкий отказ рождения — участник
    /// пропускается. Пока пешка готовится, основа видит её как рождающуюся; запись в индексе она
    /// получает только готовой, а не подготовившаяся остаётся в модели среди не родившихся. В конце — пересчёт
    /// положения и переход в «бой» или, если сторона пуста, в «конец игры». Один экземпляр — один запуск.
    /// </summary>
    internal sealed class BattleLoadFromDataProcess : BattleProcess
    {
        private readonly BattleSetup _setup;
        private readonly float _hpShare;
        private readonly float _manaShare;
        private readonly IReadOnlyList<IPawnExtension> _pawnExtensions;

        /// <summary>Загрузка из состава</summary>
        /// <param name="setup">Проверенный состав</param>
        /// <param name="hpShare">Стартовая доля HP</param>
        /// <param name="manaShare">Стартовая доля маны</param>
        /// <param name="pawnExtensions">Проверенный список расширений пешки</param>
        internal BattleLoadFromDataProcess(BattleSetup setup, float hpShare, float manaShare,
            IReadOnlyList<IPawnExtension> pawnExtensions)
            : base(BattleProcessKind.LoadFromData, "Battle: load from setup", FailProcess)
        {
            _setup = setup;
            _hpShare = hpShare;
            _manaShare = manaShare;
            _pawnExtensions = pawnExtensions;
        }

        /// <summary>Наблюдатель, рождение по участникам, затем завершение загрузки</summary>
        /// <param name="cancellationToken">Отмена загрузчиком</param>
        protected override async UniTask RunStepsAsync(CancellationToken cancellationToken)
        {
            Data.Size = _setup.Side0.Count + _setup.Side1.Count;
            Data.Progress = 0;
            if (!await WaitIdleAndFrameAsync(cancellationToken)
                || !BattleStateMachine.Step(Begin)
                || !await WaitIdleAndFrameAsync(cancellationToken))
                return;

            var guids = new HashSet<string>(StringComparer.Ordinal);
            if (!await RunSideAsync(_setup.Side0, 0, guids, cancellationToken)
                || !await RunSideAsync(_setup.Side1, 1, guids, cancellationToken))
                return;

            while (!BattleStateMachine.Step(() => BattleIdleController.RecalculatePositions(() => IsPaused)))
                if (IsPaused || !await WaitIdleAndFrameAsync(cancellationToken))
                    return;

            BattleStateMachine.Step(() =>
                BattleStateMachine.CompleteLoading(this, BattleOutcomeController.CheckEmpty(), null));
        }

        /// <summary>Запуск бросков, затем Наблюдатель: носители поставщиков уже могут бросать</summary>
        /// <returns>Наблюдатель готов: true; «Отказ» — false</returns>
        private static bool Begin()
        {
            BattleRollController.StartNew();
            return BattleObserverController.Create();
        }

        private async UniTask<bool> RunSideAsync(IReadOnlyList<IBattleParticipant> side, int number,
            HashSet<string> guids, CancellationToken cancellationToken)
        {
            for (var i = 0; i < side.Count; i++)
            {
                Data.Progress++;
                var participant = side[i];
                BattleStateMachine.Step(() => Birth(participant, number, guids));
                if (IsPaused || !await WaitIdleAndFrameAsync(cancellationToken))
                    return false;
            }

            return !IsPaused;
        }

        /// <remarks>
        /// Исключение подготовки уходит вызывающему («Отказ»), но пешка сначала переходит в не родившиеся: рождающейся
        /// вне подготовки нет
        /// </remarks>
        /// <returns>Пешка рождена: true; участник пропущен или процесс остановлен — false</returns>
        private bool Birth(IBattleParticipant participant, int side, HashSet<string> guids)
        {
            var guid = participant.Guid;
            if (!string.IsNullOrEmpty(guid) && !guids.Add(guid))
                return Skip($"guid «{guid}» повторяется — участник пропущен");

            var birth = participant.CreateBirthData();
            if (IsPaused)
                return false;
            if (birth == null)
                return Skip($"участник «{guid}» не отдал данные рождения — пропущен");

            var pawn = PawnCreationController.CreateFromBirth(
                BattleSetupController.CreateBirthData(birth, _hpShare, _manaShare), _pawnExtensions, out var traits);
            if (IsPaused)
                return false;
            if (pawn == null)
                return Skip($"пешка участника «{guid}» не родилась — участник пропущен");

            var data = BattleController.Data;
            data.SetBirthingPawn(pawn);
            BattleRoster.Instance.Rebuild();
            bool prepared;
            try
            {
                prepared = pawn.PrepareBirth(traits);
            }
            catch
            {
                data.SetBirthingPawn(null);
                data.AddNotBorn(pawn);
                BattleRoster.Instance.Rebuild();
                throw;
            }

            if (IsPaused)
                return false;

            data.SetBirthingPawn(null);
            if (prepared)
                data.Index.AddEntry(pawn, side, guid, string.IsNullOrEmpty(guid) ? null : participant, false);
            else
                data.AddNotBorn(pawn);
            BattleRoster.Instance.Rebuild();
            return prepared || Skip($"пешка участника «{guid}» не подготовилась — участник пропущен, пешка " +
                                    "остаётся в бою среди не родившихся");
        }

        private static bool Skip(string message)
        {
            BattleTools.Warning($"Загрузка боя из состава: {message}.");
            return false;
        }

        private static void FailProcess(string text, Exception exception) =>
            BattleFaultController.Fail(BattleFailureSource.BattleException, text, exception);
    }
}
