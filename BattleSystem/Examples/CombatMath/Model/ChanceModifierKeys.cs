namespace Vortex.BattleSystem.Examples.CombatMath.Model
{
    /// <summary>Ключи модификаторов шансов</summary>
    /// <remarks>
    /// Модификатор по этим ключам — только прибавка, в процентных пунктах. Величина модификатора — ×100: +5 пунктов =
    /// 500. Пункты — целые: величина, не кратная 100, — исключение расчёта.
    /// </remarks>
    public static class ChanceModifierKeys
    {
        /// <summary>Шанс уклонения; пешка — цель</summary>
        public const string Dodge = "dodge";

        /// <summary>Шанс крита; пешка — атакующий</summary>
        public const string Crit = "crit.chance";
    }
}
