using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Vortex.BattleSystem.Examples.Battle.Model;
using Vortex.BattleSystem.Examples.Battle.Model.Enums;
using Vortex.Core.SaveSystem;
using Vortex.Core.SaveSystem.Bus;
using Vortex.Core.System.ProcessInfo;
using Vortex.Sdk.Core.GameCore;

namespace Vortex.BattleSystem.Examples.Battle.Controllers
{
    /// <summary>
    /// Участник системы сохранений: отдаёт строку снимка по этапу боя и принимает снимок при загрузке игры в черновик
    /// приёма; черновик применяется к бою по завершении загрузки сохранения — после всех участников, в том числе после
    /// выхода прежней игры в «выключено» в начале загрузки. Один экземпляр на домен.
    /// </summary>
    /// <remarks>
    /// Исключений наружу не выпускает: система сохранений обходит участников одним контуром, и исключение одного
    /// оборвало бы остальных. Черновик очищается в начале каждой загрузки сохранения и на старте сессии; выход боя в
    /// «выключен» его не трогает.
    /// </remarks>
    internal sealed class BattleSaveable : ISaveable
    {
        /// <summary>Единственный экземпляр — его регистрирует самозапуск боя</summary>
        internal static readonly BattleSaveable Instance = new();

        private const string SaveId = "BattleExample";
        private const string SnapshotKey = "snapshot";

        private static readonly ProcessData Process = new(SaveId);

        private bool _hasDraft;
        private BattleSnapshot _draftSnapshot;
        private string _draftProblem;

        private BattleSaveable()
        {
        }

        /// <summary>Ключ боя в сохранении</summary>
        public string GetSaveId() => SaveId;

        /// <summary>Данных процесса нет: долгой работы внутри загрузки игры у боя нет</summary>
        public ProcessData GetProcessInfo() => Process;

        /// <summary>
        /// Строка снимка на момент вызова: «выключен» — боя нет; «ожидание подтверждения» — отложенный снимок; «загрузка»
        /// из снимка — этот же снимок, из состава — боя нет; «бой», «конец игры», «отказ» — последний; «сохранение» —
        /// итоговый. Снимка нет — боя нет (в «загрузке», «бою», «конце игры», «отказе» — с предупреждением). Исключение —
        /// «Отказ», ответ — боя нет
        /// </summary>
        /// <param name="cancellationToken">Отмена сохранения</param>
        public UniTask<Dictionary<string, string>> GetSaveData(CancellationToken cancellationToken)
        {
            var result = new Dictionary<string, string>();
            try
            {
                var snapshot = SelectSnapshot();
                if (snapshot != null)
                    result.Add(SnapshotKey, BattleSnapshotCodec.Write(snapshot));
            }
            catch (Exception exception)
            {
                result.Clear();
                BattleFaultController.Fail(BattleFailureSource.BattleException, "сохранение боя прервано исключением",
                    exception);
            }

            return UniTask.FromResult(result);
        }

        /// <summary>
        /// Приём снимка при загрузке игры: строка разбирается и проверяется, итог — снимок или признак «битый» —
        /// кладётся в черновик. Модель боя не меняется, к адаптеру и поставщику хода бой не обращается
        /// </summary>
        /// <param name="cancellationToken">Отмена загрузки</param>
        public UniTask OnLoad(CancellationToken cancellationToken)
        {
            try
            {
                var data = SaveController.GetData(SaveId);
                if (!data.TryGetValue(SnapshotKey, out var text))
                    return UniTask.CompletedTask;

                _draftSnapshot = BattleSnapshotCodec.Read(text, out _draftProblem);
                _hasDraft = true;
            }
            catch (Exception exception)
            {
                _draftSnapshot = null;
                _draftProblem = $"приём снимка прерван исключением: {exception}";
                _hasDraft = true;
            }

            return UniTask.CompletedTask;
        }

        /// <summary>
        /// Начало загрузки сохранения: черновик очищается; загрузка обновляет игровую сессию, поэтому идущий бой
        /// гасится сигналом — так же, как при выходе игры в «выключено» (без переноса)
        /// </summary>
        internal void BeginLoad()
        {
            ClearDraft();
            BattleStateMachine.Signal(StopRunningBattle);
        }

        /// <summary>Очистить черновик приёма</summary>
        internal void ClearDraft()
        {
            _hasDraft = false;
            _draftSnapshot = null;
            _draftProblem = null;
        }

        /// <summary>
        /// Применить черновик по завершении загрузки сохранения: корректный снимок — «ожидание подтверждения», битый —
        /// «Отказ»; черновика нет — бой не меняется. Игра выключена — загрузка сорвалась или из игры вышли: черновик
        /// отбрасывается с предупреждением, иначе бой попал бы в следующую игру и в её сохранение. Бой, начатый во время
        /// загрузки, гасится так же, как в её начале, затем применяется черновик. После вызова черновик пуст
        /// </summary>
        /// <remarks>
        /// При сбое загрузки игра выходит в «выключено» раньше, чем приходит оповещение о завершении: она узнаёт о сбое из
        /// <see cref="SaveController.OnLoaded"/>, которое предшествует <see cref="SaveController.OnLoadComplete"/>
        /// </remarks>
        internal void ApplyDraft()
        {
            if (!_hasDraft)
                return;

            var snapshot = _draftSnapshot;
            var problem = _draftProblem;
            ClearDraft();
            if (GameController.GetState() == GameStates.Off)
            {
                BattleTools.Warning("Бой из сохранения отброшен: загрузка завершилась, а игра выключена — загрузка " +
                                    "сорвалась или из игры вышли.");
                return;
            }

            StopRunningBattle();

            if (snapshot != null)
                BattleStateMachine.EnterAwaiting(snapshot);
            else
                BattleFaultController.FailFromOff(BattleFailureSource.SaveLoadFailure,
                    $"снимок боя из сохранения битый: {problem}");
        }

        private static void StopRunningBattle()
        {
            var state = BattleController.Data.State;
            if (state == BattleState.Off)
                return;

            BattleTools.Warning($"Загрузка сохранения обновляет игровую сессию — идущий бой (этап «{state}») " +
                                "гасится без переноса.");
            BattleStateMachine.EnterOff(true);
        }

        private static BattleSnapshot SelectSnapshot()
        {
            var data = BattleController.Data;
            switch (data.State)
            {
                case BattleState.Off:
                    return null;
                case BattleState.AwaitingConfirmation:
                case BattleState.Saving:
                    return data.LastSnapshot;
                default:
                    if (data.LastSnapshot == null)
                        BattleTools.Warning($"Сохранение без боя: в «{data.State}» у боя нет согласованного снимка.");
                    return data.LastSnapshot;
            }
        }
    }
}
