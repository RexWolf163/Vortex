namespace Vortex.BattleSystem.Examples.AbilityLogics.Abstractions
{
    /// <summary>
    /// Логика, которая относится не ко всей черте, а к одной — ближайшей ниже по списку: условие
    /// <see cref="LogicCondition"/>, счётчик срабатываний баффа.
    /// </summary>
    /// <remarks>
    /// Такие логики подряд относятся к одной и той же логике под ними, порядок между ними не важен. Какая это логика,
    /// отвечает <see cref="Bus.AbilityLogicsBus.GetGoverned"/>.
    /// </remarks>
    public interface IGoverningLogic
    {
    }
}
