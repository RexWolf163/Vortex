namespace Vortex.BattleSystem.Examples.BattleUi.Models.BattleLog
{
    /// <summary>
    /// Вид события боя в журнале. Ключ фразы пункта — имя вида; у удара и итога — с уточнением через точку
    /// (<c>Hit.Damage</c>, <c>BattleResult.Win</c>). Порядок значений хранится в префабах панелей: новые — только в конец
    /// </summary>
    public enum BattleLogEntryType
    {
        /// <summary>Бой начался</summary>
        BattleStart,

        /// <summary>Ход бойца</summary>
        TurnStart,

        /// <summary>Боец пропускает ход</summary>
        SkipTurn,

        /// <summary>Боец применил способность</summary>
        AbilityUsed,

        /// <summary>Чем кончилось применение для одной цели</summary>
        Hit,

        /// <summary>Применивший вернул здоровье нанесённым уроном</summary>
        TriggerHeal,

        /// <summary>Бафф лёг на цель</summary>
        BuffApplied,

        /// <summary>Бафф не лёг на цель</summary>
        BuffFailed,

        /// <summary>Бафф снят способностью</summary>
        BuffDispelled,

        /// <summary>У баффа кончился срок</summary>
        BuffExpired,

        /// <summary>Урон от баффа в начале хода</summary>
        BuffDamage,

        /// <summary>Боец пал</summary>
        Death,

        /// <summary>Павший боец вернулся в бой</summary>
        Revive,

        /// <summary>Бой закончен</summary>
        BattleResult
    }
}
