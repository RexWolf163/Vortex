namespace Vortex.Sdk.Quests.Diagnostics
{
    /// <summary>
    /// Причина смены состояния квеста или событие квеста без смены состояния (прогрев, точка старта).
    /// Пишется в журнал монитора квестов (только редактор); в билде — аргумент без эффекта.
    /// Новые значения добавляются только в конец.
    /// </summary>
    public enum TransitionReason
    {
        /// <summary>Unset → Locked на новой игре или загрузке</summary>
        Init,

        /// <summary>Условия старта выполнены: Locked → Ready</summary>
        ConditionsMet,

        /// <summary>Запуск логик: Ready → InProgress</summary>
        Started,

        /// <summary>Продолжение InProgress-квеста после загрузки (запись без смены состояния)</summary>
        Restored,

        /// <summary>Все логики пройдены: InProgress → Reward</summary>
        LogicsDone,

        /// <summary>Наград нет: Reward → Completed</summary>
        AutoCompleteNoRewards,

        /// <summary>Логика вернула false: → Failed / Locked (UnFailable)</summary>
        LogicFailed,

        /// <summary>Исключение в логике или выход из цикла в незавершённом состоянии: принудительный Completed</summary>
        LogicException,

        /// <summary>Награды выданы: Reward → Completed</summary>
        RewardsGiven,

        /// <summary>Исключение при выдаче наград: Reward → Completed</summary>
        RewardException,

        /// <summary>Сработали условия прерывания: → Blocked</summary>
        Interrupted,

        /// <summary>Условия прерывания снялись: Blocked → Locked</summary>
        Unblocked,

        /// <summary>Сброс в Unset при GameStates.Off / Loading</summary>
        GameStateReset,

        /// <summary>Действие из монитора квестов</summary>
        DebugAction,

        /// <summary>Квест прогрет (запись без смены состояния)</summary>
        WarmSet,

        /// <summary>Прогрев отклонён: конечное состояние или Blocked, индекс недоступен или не текущий</summary>
        WarmSetRejected,

        /// <summary>Прогрев снят явно (самосброс в Reward/Completed/Failed/Blocked отдельно не пишется)</summary>
        WarmCleared,

        /// <summary>Снятие прогрева отклонено: индекс недоступен или не текущий</summary>
        WarmClearRejected,

        /// <summary>Задана точка старта восстановления (номер логики — в записи)</summary>
        RestoreFromSet,

        /// <summary>Точка старта отклонена: вне события подготовки, квест не в процессе, номер вне диапазона или раньше обычной точки</summary>
        RestoreFromRejected,

        /// <summary>Точка старта применена при восстановлении квеста</summary>
        RestoreFromApplied
    }

    /// <summary>
    /// Набор условий квеста, проверку которого фиксирует монитор.
    /// </summary>
    public enum ConditionSetKind
    {
        Start,
        Interrupt
    }
}
