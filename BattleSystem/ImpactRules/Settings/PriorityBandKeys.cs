namespace Vortex.BattleSystem.ImpactRules.Settings
{
    /// <summary>
    /// Ключи рядов шкалы приоритетов по умолчанию. Значения сохраняются в ассете настроек — не менять.
    /// </summary>
    public static class PriorityBandKeys
    {
        /// <summary>Блоки и иммунитеты</summary>
        public const string Blocks = "base.band.blocks";

        /// <summary>Аддитивные коррекции</summary>
        public const string Additive = "base.band.additive";

        /// <summary>Мультипликативные коррекции</summary>
        public const string Multiplicative = "base.band.multiplicative";

        /// <summary>Отмена</summary>
        public const string Cancel = "base.band.cancel";

        /// <summary>Реакции на итог</summary>
        public const string Result = "base.band.result";

        /// <summary>Ограничение ресурса (для логики-ограничителя, если её выберет вёрстка)</summary>
        public const string ResourceLimit = "base.band.resource-limit";

        /// <summary>Округление</summary>
        public const string Rounding = "base.band.rounding";

        /// <summary>Эффекты наложения и снятия — неизменяемый ряд</summary>
        public const string Effects = "base.band.effects";

        /// <summary>Валидатор — неизменяемый ряд</summary>
        public const string Validator = "base.band.validator";

        /// <summary>Ключ неизменяемого ряда: эффектов или валидатора; сравнение — порядковое</summary>
        /// <param name="key">Ключ ряда</param>
        public static bool IsReserved(string key) =>
            string.Equals(key, Effects, System.StringComparison.Ordinal) ||
            string.Equals(key, Validator, System.StringComparison.Ordinal);
    }
}
