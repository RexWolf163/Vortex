namespace Vortex.BattleSystem.Examples.AbilityLogics.Model
{
    /// <summary>
    /// Условия одной логики способности или баффа: числа условий, которые стоят в слотах прямо над ней.
    /// </summary>
    public sealed class LogicConditions
    {
        /// <summary>Условий над логикой нет: она работает всегда</summary>
        internal static readonly LogicConditions None = new(null, null, null);

        /// <summary>Условия логики</summary>
        /// <param name="chancePercent">Шанс сработать, целые проценты; null — условия нет</param>
        /// <param name="healthThresholdPercent">Порог здоровья цели, целые проценты; null — условия нет</param>
        /// <param name="buffDodgeAdjustment">
        /// Поправка к шансу цели увернуться от баффа, процентные пункты; null — условия нет
        /// </param>
        internal LogicConditions(int? chancePercent, int? healthThresholdPercent, int? buffDodgeAdjustment)
        {
            ChancePercent = chancePercent ?? 100;
            HealthThresholdPercent = healthThresholdPercent;
            BuffDodgeAdjustment = buffDodgeAdjustment;
        }

        /// <summary>Шанс сработать, целые проценты; условия нет — 100</summary>
        public int ChancePercent { get; }

        /// <summary>
        /// Порог здоровья цели, целые проценты максимума: логика действует строго ниже; null — здоровье не важно
        /// </summary>
        public int? HealthThresholdPercent { get; }

        /// <summary>
        /// Поправка к шансу цели увернуться от баффа, целые процентные пункты, любого знака; null — от баффа не
        /// уворачиваются
        /// </summary>
        public int? BuffDodgeAdjustment { get; }
    }
}
