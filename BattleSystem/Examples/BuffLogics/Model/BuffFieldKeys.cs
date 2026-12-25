namespace Vortex.BattleSystem.Examples.BuffLogics.Model
{
    /// <summary>
    /// Ключи полей черты-баффа; значения полей — ×100. Ключи хранятся в пресетах и сохранениях — не менять.
    /// </summary>
    public static class BuffFieldKeys
    {
        /// <summary>
        /// Остаток: сколько концов хода носителя, получений урона или срабатываний бафф ещё проживёт; 0 — бафф погашен
        /// </summary>
        public const string Remaining = "buff.remaining";

        /// <summary>
        /// Остаток срабатываний у баффа с двумя сроками: в <see cref="Remaining"/> у него ходы или получения урона.
        /// Единственный срок в срабатываниях хранится в <see cref="Remaining"/>, а это поле остаётся 0
        /// </summary>
        public const string Triggers = "buff.triggers";

        /// <summary>Сила: величина действия баффа; у кровотечения — посчитанный при наложении урон</summary>
        public const string Strength = "buff.strength";

        /// <summary>
        /// Номер типа урона в списке настроек Combat math, от 1. Есть только у кровотечения: оно пишет его при наложении
        /// и читает при срабатывании
        /// </summary>
        public const string DamageType = "buff.damage-type";
    }
}
