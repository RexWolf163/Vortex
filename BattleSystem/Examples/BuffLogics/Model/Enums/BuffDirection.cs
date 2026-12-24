namespace Vortex.BattleSystem.Examples.BuffLogics.Model
{
    /// <summary>
    /// Больше или меньше становится то, что меняет бафф. Это не знак модификатора: «получаемый урон больше» —
    /// отрицательное сопротивление, знак выводит логика. Значения сохраняются в пресетах — не менять, новые — в конец
    /// </summary>
    public enum BuffDirection
    {
        /// <summary>Больше</summary>
        Increase = 0,

        /// <summary>Меньше</summary>
        Decrease = 1
    }
}
