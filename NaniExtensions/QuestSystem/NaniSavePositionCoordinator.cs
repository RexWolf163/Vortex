using System;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Vortex.NaniExtensions.Core;
using Vortex.NaniExtensions.QuestSystem.Logics;
using Vortex.NaniExtensions.SaveSystem;
using Vortex.Sdk.Core.GameCore;
using Vortex.Sdk.Quests;

namespace Vortex.NaniExtensions.QuestSystem
{
    /// <summary>
    /// Координатор восстановления позиции квестовой цепочки при загрузке (2.4): на событии подготовки квестов проверяет
    /// снимок, ставит квест-источник на его <see cref="WaitStopNaniScript"/>, сразу занимает шлюз запуска и выставляет
    /// корень цепочки (чтобы ожидание не открылось до запуска), а на следующем кадре применяет снимок через шов.
    /// </summary>
    /// <remarks>
    /// Снимок без квеста-источника (свой механизм разработчика) не трогается. Любой отказ подготовки — квест не
    /// трогается, переменные — старта цепочки, ошибка в лог. Шлюз берётся до точки старта квеста (её не отменить).
    /// </remarks>
    internal static class NaniSavePositionCoordinator
    {
        [RuntimeInitializeOnLoadMethod]
        private static void Init()
        {
            QuestController.OnLoadPreparation -= OnLoadPreparation;
            QuestController.OnLoadPreparation += OnLoadPreparation;
        }

        private static void OnLoadPreparation()
        {
            var snapshot = GameController.Get<NaniSaveSnapshotData>();
            var root = snapshot.ChainRootScript;
            var guid = snapshot.SourceQuestGuid;
            if (string.IsNullOrEmpty(root) || string.IsNullOrEmpty(guid))
                return;

            // Копия — синхронно: сейв в окне до шва при занятом шлюзе стёр бы общий снимок
            var copy = NaniSavePositionSeam.CopyCurrentSnapshot();

            // Точка отката (позицию при сохранении снять было нельзя): квест не трогаем — он начнёт цепочку с начала
            // по-старому, но с переменными её старта, а не с переменными середины сцены из сейва
            if (string.IsNullOrEmpty(copy.ScriptPath))
            {
                NaniDataSaveController.ApplyChainStartVariables(copy.ChainStartVariables);
                Debug.LogWarning($"[NaniSavePosition] Сейв без позиции цепочки «{root}» квеста {guid} — цепочка с начала с переменными её старта.");
                return;
            }

            var failure = Prepare(copy, out var quest, out var logicIndex, out var ticket);
            if (failure == null)
            {
                ContinueAsync(ticket, quest, logicIndex, copy).Forget();
                return;
            }

            NaniDataSaveController.ApplyChainStartVariables(copy.ChainStartVariables);
            Debug.LogError($"[NaniSavePosition] Позиция цепочки «{root}» квеста {guid} не восстанавливается: {failure} — загрузка по-старому.");
        }

        private static string Prepare(NaniSaveSnapshotData snapshot, out QuestModel quest, out int logicIndex,
            out NaniStartTicket ticket)
        {
            quest = null;
            logicIndex = -1;
            ticket = null;
            if (snapshot.SourceWaitStopOrdinal < 0)
                return "нет номера ловящей WaitStop";
            if (string.IsNullOrEmpty(snapshot.SceneStateJson))
                return "нет состояния сцены";
            if (!GameController.Get<QuestModels>().Index.TryGetValue(snapshot.SourceQuestGuid, out quest)
                || quest?.Logics == null)
                return "квест не найден";
            if (quest.State != QuestState.InProgress)
                return $"квест в состоянии {quest.State}";

            logicIndex = WaitStopNaniScript.FindWaitStopLogicIndex(quest.Logics, snapshot.SourceWaitStopOrdinal);
            if (logicIndex < 0 || !((WaitStopNaniScript)quest.Logics[logicIndex]).CatchesRoot(snapshot.ChainRootScript))
                return "WaitStop по номеру не найдена или не ловит корень";

            ticket = NaniWrapper.TryAcquireStartGate();
            if (ticket == null)
                return "шлюз запуска занят";
            if (!quest.SetRestoreFrom(logicIndex))
            {
                NaniWrapper.ReleaseStartGate(ticket);
                ticket = null;
                return "точка старта квеста отклонена";
            }

            NaniWrapper.SetChainState(ticket, snapshot.ChainRootScript, false, null, -1, null);
            if (!quest.SetWarm())
                Debug.LogWarning($"[NaniSavePosition] Квест {snapshot.SourceQuestGuid}: прогрев отклонён — восстановление без приоритета.");
            return null;
        }

        private static async UniTaskVoid ContinueAsync(NaniStartTicket ticket, QuestModel quest, int logicIndex,
            NaniSaveSnapshotData snapshot)
        {
            try
            {
                // После прохода квестов при загрузке (прерывания — в LateUpdate через TimeController)
                await UniTask.NextFrame(PlayerLoopTiming.PostLateUpdate);
                if (!NaniWrapper.HoldsStartGate(ticket))
                    return;

                if (!StillWaiting(quest, logicIndex, snapshot))
                {
                    NaniWrapper.SetChainState(ticket, null, false, null, -1, null);
                    NaniDataSaveController.ApplyChainStartVariables(snapshot.ChainStartVariables);
                    quest.ClearWarm();
                    NaniWrapper.ReleaseStartGate(ticket);
                    Debug.LogWarning($"[NaniSavePosition] Квест {snapshot.SourceQuestGuid} не ждёт на своей WaitStop — позиция не применяется.");
                    return;
                }

                await NaniSavePositionSeam.ApplyAsync(ticket, snapshot, () =>
                {
                    var waiting = StillWaiting(quest, logicIndex, snapshot);
                    quest.ClearWarm();
                    return waiting;
                });
            }
            catch (Exception exception)
            {
                // Fail-fast: шлюз остаётся занятым до границы сессии
                Debug.LogException(exception);
            }
        }

        // Квест тот же (не новая загрузка), в процессе и стоит на ловящей WaitStop
        private static bool StillWaiting(QuestModel quest, int logicIndex, NaniSaveSnapshotData snapshot) =>
            GameController.Get<QuestModels>().Index.TryGetValue(snapshot.SourceQuestGuid, out var current)
            && ReferenceEquals(current, quest)
            && quest.State == QuestState.InProgress
            && quest.Logics[logicIndex] is WaitStopNaniScript waitStop
            && waitStop.IsWaiting;
    }
}
