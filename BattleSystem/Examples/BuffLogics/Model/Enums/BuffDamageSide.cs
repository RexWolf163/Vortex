namespace Vortex.BattleSystem.Examples.BuffLogics.Model
{
    /// <summary>
    /// Какой урон меняет бафф: который носитель наносит или который получает. Значения сохраняются в пресетах — не
    /// менять, новые — в конец
    /// </summary>
    public enum BuffDamageSide
    {
        /// <summary>Наносимый носителем</summary>
        Dealt = 0,

        /// <summary>Получаемый носителем</summary>
        Received = 1
    }
}
