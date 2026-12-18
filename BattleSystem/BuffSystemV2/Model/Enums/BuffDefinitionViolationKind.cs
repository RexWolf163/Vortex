namespace Vortex.BattleSystem.BuffSystemV2.Model.Enums
{
    /// <summary>
    /// Причина нарушения правил построения описания баффа — результат общего перечислителя нарушений (рантайм-построение
    /// и самопроверка пресета, отклонение О-74). Не сохраняется; значения явные, новые — только в конец.
    /// </summary>
    internal enum BuffDefinitionViolationKind
    {
        /// <summary>Список логик не задан (битый ассет или сбой переноса пресета в запись)</summary>
        ListMissing = 0,

        /// <summary>Пустой слот основного списка</summary>
        EmptySlot = 1,

        /// <summary>Один экземпляр логики стоит в двух слотах (сравнение по ссылке, отклонение О-76)</summary>
        SharedInstance = 2,

        /// <summary>Id слота не задан</summary>
        EmptySlotId = 3,

        /// <summary>Id слота повторяет id более раннего слота (вместе со слотом «вне боя»)</summary>
        RepeatedSlotId = 4,

        /// <summary>Объявления своих или чужих ключей метаданных не заданы (null)</summary>
        KeysNotDeclared = 5,

        /// <summary>Пустое имя своего ключа метаданных</summary>
        EmptyKeyName = 6,

        /// <summary>Имя своего ключа содержит разделитель записи метаданных</summary>
        KeyHasSeparator = 7,

        /// <summary>Имя своего ключа повторяет ключ более раннего владельца в пресете</summary>
        RepeatedKeyName = 8,

        /// <summary>У читаемого чужого ключа нет владельца в пресете</summary>
        ForeignKeyWithoutOwner = 9,

        /// <summary>Логика «вне боя» стоит в основном списке</summary>
        OutOfBattleInMainList = 10,

        /// <summary>Логика основного списка не объявляет ни одного вида обращения</summary>
        NoCallKinds = 11,

        /// <summary>Логика слота «вне боя» объявляет вид обращения вне входа в бой, выхода из боя и такта Idle</summary>
        OutOfBattleCallKind = 12,

        /// <summary>Логика слота «вне боя» объявляет и «модификаторы вне боя», и «откладывает эффекты применения»</summary>
        OutOfBattleDeclarationConflict = 13
    }
}
