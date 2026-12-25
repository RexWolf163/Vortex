namespace Vortex.BattleSystem.Examples.BattleUi.View.Handlers.FighterList
{
    /// <summary>
    /// Фильтр списка персонажей (<see cref="FighterCardList"/>) по стороне бойца относительно игрока
    /// </summary>
    public enum FighterListFilter
    {
        /// <summary>
        /// Все бойцы
        /// </summary>
        All,

        /// <summary>
        /// Противники игрока (<see cref="BattleSides.Enemy"/>)
        /// </summary>
        Enemies,

        /// <summary>
        /// Бойцы игрока (<see cref="BattleSides.Player"/>)
        /// </summary>
        Allies,
    }
}
