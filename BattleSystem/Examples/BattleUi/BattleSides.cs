namespace Vortex.BattleSystem.Examples.BattleUi
{
    /// <summary>
    /// Стороны боя в этой игре: какая из двух сторон — игрока. Бой знает стороны только по номерам
    /// </summary>
    public static class BattleSides
    {
        /// <summary>Сторона игрока</summary>
        public const int Player = 0;

        /// <summary>Сторона противника</summary>
        public const int Enemy = 1;

        /// <summary>Сколько сторон в бою</summary>
        public const int Count = 2;
    }
}
