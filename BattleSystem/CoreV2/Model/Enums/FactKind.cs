namespace Vortex.BattleSystem.CoreV2.Model.Enums
{
    /// <summary>
    /// Вид факта отчёта расчёта — событие действия, не число (числа живут в кадрах). Закрытый перечень ядра; события
    /// субпакетов вне перечня — <see cref="DomainFact"/> с ключом. Уровень вида задаёт таблица настроек ядра.
    /// Сохраняется в таблице уровней: Unity хранит значение числом — имена и значения не менять, новые — только в конец.
    /// </summary>
    public enum FactKind
    {
        /// <summary>Бросок шанса и его результат (пишет логика явно)</summary>
        ChanceRoll = 0,

        /// <summary>Бафф наложен</summary>
        BuffApplied = 1,

        /// <summary>Бафф снят</summary>
        BuffRemoved = 2,

        /// <summary>Бафф истёк (снятие по клапану, открытому логикой или правилами)</summary>
        BuffExpired = 3,

        /// <summary>Бафф заменён новым того же пресета</summary>
        BuffReplaced = 4,

        /// <summary>Бафф обновлён новым того же пресета</summary>
        BuffRefreshed = 5,

        /// <summary>Потеря баффа: новый не лёг — прежний сильнее</summary>
        BuffLost = 6,

        /// <summary>Повторный запрос снятия при уже открытом клапане — без эффекта</summary>
        RemovalRequestRepeated = 7,

        /// <summary>Отложенный вызов поставлен в очередь кадра</summary>
        DeferredQueued = 8,

        /// <summary>Реакция пропущена: логика уже на пути цепочки источников</summary>
        ReactionSkipped = 9,

        /// <summary>
        /// Вызов отменён: экземпляр снят раньше в действии (отложенный вызов, опрос, реакция)
        /// </summary>
        DeferredCancelled = 10,

        /// <summary>Ранний выход с ошибкой (дублирует ошибку в логе)</summary>
        EarlyExit = 11,

        /// <summary>Доменный факт субпакета с ключом; уровень — по таблице доменных ключей</summary>
        DomainFact = 12
    }
}
