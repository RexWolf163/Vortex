namespace Vortex.BattleSystem.Examples.BattleUi.Models
{
    /// <summary>
    /// Тип способности: по первой атакующей, хилящей или повышающей сопротивление логике
    /// (<see cref="Controllers.AbilityValuesCache.GetKind"/>). По нему — отображение способности и фраза журнала боя
    /// </summary>
    public enum AbilityKind
    {
        /// <summary>
        /// Нет ни атакующей, ни хилящей, ни повышающей сопротивление логики
        /// </summary>
        Default,

        /// <summary>
        /// Первая из таких логик — атакующая
        /// </summary>
        Attack,

        /// <summary>
        /// Первая из таких логик — хилящая
        /// </summary>
        Heal,

        /// <summary>
        /// Первая из таких логик — наложение баффа, повышающего сопротивление урону любого типа
        /// </summary>
        Resist,
    }
}
