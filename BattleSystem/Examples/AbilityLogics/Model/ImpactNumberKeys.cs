namespace Vortex.BattleSystem.Examples.AbilityLogics.Model
{
    /// <summary>
    /// Показатели чисел запроса предрасчёта и событий с шансом. Список открыт: логика другого пакета называет свой ключ и
    /// его единицу.
    /// </summary>
    /// <remarks>
    /// Шансы — целые проценты, как их дал расчёт: в числах запроса бывают ниже 0 и выше 100, для показа их ограничивает
    /// интерфейс. Урона, лечения и гибели цели здесь нет: их показывает проба — изменениями здоровья и маны.
    /// </remarks>
    public static class ImpactNumberKeys
    {
        /// <summary>Число ударов, штуки</summary>
        public const string HitCount = "impact.hit-count";

        /// <summary>Шанс цели увернуться, целые проценты</summary>
        public const string DodgeChance = "impact.chance.dodge";

        /// <summary>Шанс крита, целые проценты</summary>
        public const string CritChance = "impact.chance.crit";

        /// <summary>
        /// Шанс добивания, целые проценты. Только показатель события пробы: в числах запроса его нет — сработает ли
        /// добивание, видно лишь после удара
        /// </summary>
        public const string ExecuteChance = "impact.chance.execute";

        /// <summary>
        /// Шанс наложить бафф, целые проценты, — уже с шансом цели увернуться от него; у баффа без условий — 100. Если
        /// баффу нужно попадание, это шанс одного наложения после попадания
        /// </summary>
        public const string BuffChance = "impact.chance.buff";

        /// <summary>
        /// Шанс воскрешения, целые проценты. У события величина — здоровье цели после удачного воскрешения, ×100
        /// </summary>
        public const string ReviveChance = "impact.chance.revive";

        /// <summary>Сколько целей этого вида заденет способность, штуки: у случайных допустимых бывает больше</summary>
        public const string TargetCount = "impact.target-count";

        /// <summary>
        /// Сколько дебаффов снимется с цели, штуки; не больше, чем на ней есть. У события пробы это число — величина, а
        /// шанс всегда 100: случайно лишь то, какие дебаффы снимутся
        /// </summary>
        public const string DispelCount = "impact.dispel-count";
    }
}
