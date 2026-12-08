using UnityEngine;
using Vortex.Sdk.Core.GameCore;
using Vortex.Sdk.Quests.Diagnostics;

namespace Vortex.Sdk.Quests
{
    /// <summary>
    /// Порядок квестов: прогрев и точка старта восстановления — сеттеры-расширения на <see cref="QuestModel"/>.
    /// Любой отказ — <c>false</c>, предупреждение в лог и запись в журнал монитора с причиной; успех — запись в журнал.
    /// Сеттеры не рассылают оповещений и не запускают перепроверку условий старта: новый порядок действует со
    /// следующего прохода.
    /// </summary>
    public static partial class QuestController
    {
        /// <summary>
        /// Идёт событие подготовки при загрузке: true только внутри его вызова в <c>LoadGameLogic</c>.
        /// Читают <see cref="SetRestoreFrom"/> (точка старта задаётся только в этом окне) и запрет запуска квестов
        /// на время события.
        /// </summary>
        private static bool _inLoadPreparation = false;

        /// <summary>
        /// Прогреть квест: в проходах контроллера он идёт раньше всех приоритетов.
        /// Отказ: квест в Reward/Completed/Failed/Blocked; индекс недоступен или не текущий (до новой игры или
        /// загрузки, в состояниях игры Off/Loading, в окне загрузки до события подготовки). При загрузке прогрев
        /// допустим начиная с события подготовки. Повторный вызов на прогретом квесте — успех и запись в журнал.
        /// Не вызывать из редакторного кода вне Play: обращение к данным игры там пересоздаёт их.
        /// </summary>
        /// <returns>true — квест прогрет</returns>
        public static bool SetWarm(this QuestModel quest)
        {
            if (!IsIndexCurrent(out var reason))
                return Reject(quest, TransitionReason.WarmSetRejected, $"прогрев: {reason}");

            if (quest.State == QuestState.Reward || quest.State == QuestState.Completed ||
                quest.State == QuestState.Failed || quest.State == QuestState.Blocked)
                return Reject(quest, TransitionReason.WarmSetRejected, $"прогрев: квест в состоянии {quest.State}");

            quest.IsWarm = true;
            QuestDiagnostics.RecordNote(quest, TransitionReason.WarmSet);
            return true;
        }

        /// <summary>
        /// Снять прогрев квеста. Отказ: индекс недоступен или не текущий (как у <see cref="SetWarm"/>).
        /// При выходе из игры и загрузке снимать не нужно: прогрев снимается сам при сбросе квеста, а также при
        /// переходе в Reward/Completed/Failed/Blocked. Возврат в Locked прогрев сохраняет — снять можно только здесь.
        /// Не вызывать из редакторного кода вне Play: обращение к данным игры там пересоздаёт их.
        /// </summary>
        /// <returns>true — прогрев снят</returns>
        public static bool ClearWarm(this QuestModel quest)
        {
            if (!IsIndexCurrent(out var reason))
                return Reject(quest, TransitionReason.WarmClearRejected, $"снятие прогрева: {reason}");

            quest.IsWarm = false;
            QuestDiagnostics.RecordNote(quest, TransitionReason.WarmCleared);
            return true;
        }

        /// <summary>
        /// Задать точку старта ближайшего восстановления: квест «в процессе» продолжит с логики
        /// <paramref name="logicIndex"/>, а не после SavePoint. Задаётся только в событии подготовки при загрузке;
        /// применяется один раз. Повторное допустимое задание в том же событии заменяет прежнее; отказ прежнее
        /// допустимое значение не трогает.
        /// Отказ: вне события подготовки; квест не в состоянии InProgress; номер вне [0, Logics.Length);
        /// номер раньше точки обычного восстановления (0 при Step == 0, иначе логика после SavePoint с Key == Step;
        /// если такого SavePoint нет — отклоняется любой номер).
        /// Не вызывать из редакторного кода вне Play.
        /// </summary>
        /// <param name="logicIndex">Номер логики в <see cref="QuestModel.Logics"/></param>
        /// <returns>true — точка задана</returns>
        public static bool SetRestoreFrom(this QuestModel quest, int logicIndex)
        {
            if (!_inLoadPreparation)
                return Reject(quest, TransitionReason.RestoreFromRejected,
                    $"точка старта {logicIndex}: вне события подготовки при загрузке", logicIndex);

            if (quest.State != QuestState.InProgress)
                return Reject(quest, TransitionReason.RestoreFromRejected,
                    $"точка старта {logicIndex}: квест в состоянии {quest.State}, а не InProgress", logicIndex);

            if (logicIndex < 0 || logicIndex >= quest.Logics.Length)
                return Reject(quest, TransitionReason.RestoreFromRejected,
                    $"точка старта {logicIndex}: вне диапазона логик [0, {quest.Logics.Length})", logicIndex);

            var normalStart = GetNormalRestoreStart(quest);
            if (logicIndex < normalStart)
                return Reject(quest, TransitionReason.RestoreFromRejected,
                    $"точка старта {logicIndex}: раньше точки обычного восстановления ({normalStart})", logicIndex);

            quest.RestoreFrom = logicIndex;
            QuestDiagnostics.RecordNote(quest, TransitionReason.RestoreFromSet, $"точка старта {logicIndex}",
                logicIndex: logicIndex);
            return true;
        }

        /// <summary>
        /// Индекс контроллера годен для прогрева и его снятия. Порядок проверок важен: сначала собственный индекс,
        /// и только потом обращения к <see cref="GameController"/>.
        /// </summary>
        /// <param name="reason">Причина непригодности; null — индекс годен</param>
        private static bool IsIndexCurrent(out string reason)
        {
            if (_data == null)
            {
                reason = "нет индекса квестов (до новой игры или загрузки)";
                return false;
            }

            var state = GameController.GetState();
            if (state == GameStates.Off || state == GameStates.Loading)
            {
                reason = $"состояние игры {state}";
                return false;
            }

            if (!ReferenceEquals(_data, GameController.Get<QuestModels>()))
            {
                reason = "индекс квестов не текущий (загрузка ещё не дошла до события подготовки)";
                return false;
            }

            reason = null;
            return true;
        }

        /// <summary>
        /// Точка обычного восстановления: 0 при Step == 0, иначе логика после SavePoint с Key == Step;
        /// такого SavePoint нет — Logics.Length.
        /// </summary>
        private static int GetNormalRestoreStart(QuestModel quest) =>
            quest.Step == 0 ? 0 : FindRestoreStart(quest);

        /// <summary>
        /// Отказ операции: предупреждение в лог, запись в журнал монитора с причиной.
        /// </summary>
        /// <returns>Всегда false</returns>
        private static bool Reject(QuestModel quest, TransitionReason reason, string detail, int logicIndex = -1)
        {
            Debug.LogWarning($"[QuestController] Квест «{quest.Name}»: {detail} — отклонено");
            QuestDiagnostics.RecordNote(quest, reason, detail, logicIndex);
            return false;
        }
    }
}
