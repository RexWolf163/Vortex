namespace Vortex.BattleSystem.Examples.Vocabulary
{
    /// <summary>
    /// Ключи параметров пешки образца — строки карты параметров. Ключи сравниваются порядково (Ordinal). Значения
    /// сохраняются в данных логик — не менять; новые ключи дописывают пакеты образца по мере появления.
    /// </summary>
    public static class ExampleParameterKeys
    {
        /// <summary>Здоровье — ресурс, ограничитель <see cref="HpMax"/></summary>
        public const string Hp = "hp";

        /// <summary>Максимум здоровья — ограничитель</summary>
        public const string HpMax = "hp.max";

        /// <summary>Мана — ресурс, ограничитель <see cref="ManaMax"/></summary>
        public const string Mana = "mana";

        /// <summary>Максимум маны — ограничитель</summary>
        public const string ManaMax = "mana.max";

        /// <summary>Сила атаки</summary>
        public const string Attack = "attack";

        /// <summary>Сила способностей</summary>
        public const string Ability = "ability";

        /// <summary>Удача</summary>
        public const string Luck = "luck";

        /// <summary>Скорость — входит в формулу отсчёта хода</summary>
        public const string Speed = "speed";

        /// <summary>Отсчёт хода: на нуле пешка ходит; в начале каждого хода — новое значение по формуле</summary>
        public const string Countdown = "countdown";
    }
}
