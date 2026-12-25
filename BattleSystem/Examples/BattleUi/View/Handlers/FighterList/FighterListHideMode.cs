namespace Vortex.BattleSystem.Examples.BattleUi.View.Handlers.FighterList
{
    /// <summary>
    /// Какого бойца не показывать в списке персонажей (<see cref="FighterCardList"/>).
    /// Порядок значений совпадает с прежней галочкой «не показывать ходящего» (0 — нет, 1 — да)
    /// </summary>
    public enum FighterListHideMode
    {
        /// <summary>
        /// Показывать всех отобранных фильтром
        /// </summary>
        None,

        /// <summary>
        /// Не показывать ходящего сейчас бойца
        /// </summary>
        HideActive,

        /// <summary>
        /// Не показывать ходящего бойца, а если его фильтр не пропускает — последнего ходившего из списка; из списка ещё
        /// никто не ходил — первого в составе. Его показывает большая карточка
        /// </summary>
        HideLastActive,
    }
}
