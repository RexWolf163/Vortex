namespace Vortex.BattleSystem.ImpactRules.Model
{
    /// <summary>
    /// Ключи обязательных счётчиков основы — тематических событий пешки за действие. Они есть в наборе счётчиков каждой
    /// пешки в каждом действии; ключи индивидуальных счётчиков пешки с ними не совпадают. Счётчик — целые события
    /// (1 = событие): накопитель — события текущего кадра, значение — события за действие.
    /// </summary>
    public static class BaseCounterKeys
    {
        /// <summary>Удары за действие</summary>
        public const string Hits = "base.hits";

        /// <summary>Попытки наложения за действие; принят ли призрак — по журналу корневого кадра его корня наложения</summary>
        public const string BuffsApplied = "base.buffs.applied";

        /// <summary>Попытки снятия за действие; снят ли носитель — по журналу корневого кадра его корня снятия</summary>
        public const string BuffsRemoved = "base.buffs.removed";

        /// <summary>Все ключи обязательных счётчиков основы</summary>
        public static readonly System.Collections.Generic.IReadOnlyList<string> All =
            System.Array.AsReadOnly(new[] { Hits, BuffsApplied, BuffsRemoved });
    }
}
