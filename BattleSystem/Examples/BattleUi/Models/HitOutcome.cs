namespace Vortex.BattleSystem.Examples.BattleUi.Models
{
    /// <summary>
    /// Исход применения способности по цели — по кадру применения (<see cref="View.Show.BattleShowReader"/>)
    /// </summary>
    public enum HitOutcome
    {
        /// <summary>
        /// HP цели уменьшилось
        /// </summary>
        Damage,

        /// <summary>
        /// Удар по цели прошёл, HP не изменилось: урон поглощён
        /// </summary>
        NoDamage,

        /// <summary>
        /// HP цели выросло
        /// </summary>
        Heal,

        /// <summary>
        /// Цель увернулась — способность её не затронула
        /// </summary>
        Dodge,

        /// <summary>
        /// HP цели не изменилось, сопротивление повышено. Чтение кадра этот исход не выдаёт: такая цель —
        /// <see cref="Affected"/>
        /// </summary>
        Resist,

        /// <summary>
        /// Удара не было, HP цели не изменилось, но способность её затронула: бафф, дебафф, благословение
        /// </summary>
        Affected,
    }
}
