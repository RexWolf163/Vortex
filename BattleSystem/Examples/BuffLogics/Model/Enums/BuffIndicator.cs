namespace Vortex.BattleSystem.Examples.BuffLogics.Model
{
    /// <summary>
    /// Показатель носителя, который меняет бафф: шанс, множитель крита или получаемое лечение. Характеристики и урон
    /// сюда не входят. Значения сохраняются в пресетах — не менять, новые — в конец
    /// </summary>
    public enum BuffIndicator
    {
        /// <summary>Шанс крита</summary>
        CritChance = 0,

        /// <summary>Множитель урона при крите</summary>
        CritMultiplier = 1,

        /// <summary>Шанс уклонения</summary>
        Dodge = 2,

        /// <summary>Получаемое лечение</summary>
        HealingReceived = 3
    }
}
