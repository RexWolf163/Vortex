using UnityEngine;
using Vortex.Sdk.Quests.Diagnostics;

namespace Vortex.Sdk.Quests
{
    /// <summary>
    /// Расширение для доступа к индексу квестов
    /// </summary>
    public static partial class QuestController
    {
        public static bool IsComplete(string id) => CompletedQuests.ContainsKey(id);

        /// <summary>
        /// Квест текущей игры по GUID пресета. Нет индекса (до новой игры или загрузки) или квеста — false.
        /// </summary>
        internal static bool TryGetQuest(string id, out QuestModel quest)
        {
            quest = null;
            return _data != null && id != null && _data.Index.TryGetValue(id, out quest);
        }

        /// <summary>
        /// Прогреть квест по GUID пресета — то же, что <see cref="SetWarm(QuestModel)"/>, для систем, у которых есть
        /// только GUID. Дополнительный отказ: нет индекса квестов (до новой игры или загрузки) или квеста с таким GUID
        /// нет в индексе. Не вызывать из редакторного кода вне Play.
        /// </summary>
        /// <param name="id">GUID пресета квеста</param>
        /// <returns>true — квест прогрет</returns>
        public static bool SetWarm(string id) =>
            TryGetQuest(id, out var quest)
                ? quest.SetWarm()
                : RejectById(id, TransitionReason.WarmSetRejected, "прогрев");

        /// <summary>
        /// Снять прогрев квеста по GUID пресета — то же, что <see cref="ClearWarm(QuestModel)"/>, для систем, у которых
        /// есть только GUID. Дополнительный отказ: нет индекса квестов или квеста с таким GUID нет в индексе.
        /// Не вызывать из редакторного кода вне Play.
        /// </summary>
        /// <param name="id">GUID пресета квеста</param>
        /// <returns>true — прогрев снят</returns>
        public static bool ClearWarm(string id) =>
            TryGetQuest(id, out var quest)
                ? quest.ClearWarm()
                : RejectById(id, TransitionReason.WarmClearRejected, "снятие прогрева");

        /// <summary>
        /// Задать точку старта восстановления по GUID пресета — то же, что
        /// <see cref="SetRestoreFrom(QuestModel,int)"/> (только в событии подготовки при загрузке), для систем, у
        /// которых есть только GUID. Дополнительный отказ: нет индекса квестов или квеста с таким GUID нет в индексе.
        /// Не вызывать из редакторного кода вне Play.
        /// </summary>
        /// <param name="id">GUID пресета квеста</param>
        /// <param name="logicIndex">Номер логики в <see cref="QuestModel.Logics"/></param>
        /// <returns>true — точка задана</returns>
        public static bool SetRestoreFrom(string id, int logicIndex) =>
            TryGetQuest(id, out var quest)
                ? quest.SetRestoreFrom(logicIndex)
                : RejectById(id, TransitionReason.RestoreFromRejected, $"точка старта {logicIndex}", logicIndex);

        /// <summary>
        /// Отказ операции по GUID без модели: предупреждение в лог и запись в журнал монитора; GUID — в тексте записи
        /// (у записи без квеста поле квеста пустое).
        /// </summary>
        /// <returns>Всегда false</returns>
        private static bool RejectById(string id, TransitionReason reason, string operation, int logicIndex = -1)
        {
            var guid = id ?? "null";
            var detail = _data == null
                ? $"{operation}: нет индекса квестов (до новой игры или загрузки)"
                : $"{operation}: квест не найден в индексе";
            Debug.LogWarning($"[QuestController] Квест с GUID «{guid}»: {detail} — отклонено");
            QuestDiagnostics.RecordNote(null, reason, $"GUID «{guid}»: {detail}", logicIndex);
            return false;
        }
    }
}
