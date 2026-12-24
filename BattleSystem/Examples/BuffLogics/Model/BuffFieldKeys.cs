namespace Vortex.BattleSystem.Examples.BuffLogics.Model
{
    /// <summary>
    /// Ключи полей черты-баффа; значения полей — ×100. Ключи хранятся в пресетах и сохранениях — не менять.
    /// </summary>
    public static class BuffFieldKeys
    {
        /// <summary>
        /// Остаток: сколько концов хода носителя или полученных ударов бафф ещё проживёт; 0 — бафф погашен
        /// </summary>
        public const string Remaining = "buff.remaining";

        /// <summary>Сила: величина действия баффа; у кровотечения — посчитанный при наложении урон</summary>
        public const string Strength = "buff.strength";

        /// <summary>
        /// Номер типа урона в списке настроек Combat math, от 1. Есть только у кровотечения: оно пишет его при наложении
        /// и читает при срабатывании
        /// </summary>
        public const string DamageType = "buff.damage-type";
    }
}
