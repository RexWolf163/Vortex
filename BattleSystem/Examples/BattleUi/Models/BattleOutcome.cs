namespace Vortex.BattleSystem.Examples.BattleUi.Models
{
    /// <summary>
    /// Чем закончился заказанный бой для игрока. Имена значений попадают в переменную сценария — не переименовывать
    /// </summary>
    public enum BattleOutcome
    {
        /// <summary>Бой не начался: не прошёл проверку до старта</summary>
        None,

        /// <summary>Победа</summary>
        Win,

        /// <summary>Поражение, в том числе гибель обеих сторон</summary>
        Fail
    }
}
