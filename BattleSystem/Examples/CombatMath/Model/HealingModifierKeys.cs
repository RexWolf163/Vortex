namespace Vortex.BattleSystem.Examples.CombatMath.Model
{
    /// <summary>Ключи модификаторов лечения</summary>
    /// <remarks>
    /// Модификатор — только процент. Величина модификатора — ×100: +20 % = 2000. Проценты — целые: величина, не кратная
    /// 100, — исключение расчёта. Вклады складываются.
    /// </remarks>
    public static class HealingModifierKeys
    {
        /// <summary>
        /// Получаемое лечение; пешка — та, которую лечат. Плюс усиливает, минус снижает: −40 % = −4000; при сумме
        /// −100 % и ниже лечение равно 0
        /// </summary>
        public const string Received = "healing.received";
    }
}
