namespace Vortex.BattleSystem.Examples.AbilityLogics.Model
{
    /// <summary>
    /// Что меняет бафф у носителя — чтобы показать его число своей иконкой. Больше или меньше становится, здесь не
    /// сказано. Значения сохраняются в ассетах показа — не менять, новые — в конец
    /// </summary>
    public enum BuffEffect
    {
        /// <summary>Эффекта нет: число не от баффа, или бафф ничего из перечня не меняет</summary>
        None = 0,

        /// <summary>Наносимый урон</summary>
        DamageDealt = 1,

        /// <summary>Получаемый урон</summary>
        DamageReceived = 2,

        /// <summary>Шанс уклонения</summary>
        Dodge = 3,

        /// <summary>Шанс крита</summary>
        CritChance = 4,

        /// <summary>Множитель урона при крите</summary>
        CritMultiplier = 5,

        /// <summary>Получаемое лечение</summary>
        HealingReceived = 6,

        /// <summary>Характеристика: атака, скорость, удача и другие</summary>
        Characteristic = 7,

        /// <summary>Носитель пропускает ход</summary>
        TurnBlock = 8,

        /// <summary>Периодический урон</summary>
        PeriodicDamage = 9
    }
}
