namespace Vortex.BattleSystem.Examples.CombatMath.Model
{
    /// <summary>
    /// Вход готового урона — уже посчитанная величина и сопротивления цели, собранные операцией «готовый урон по цели»
    /// для формулы урона. Не хранится.
    /// </summary>
    /// <remarks>
    /// Урон — в фиксированной точке ×100, проценты — целые: 100 — это 100 %. Сопротивления — суммы вкладов и могут быть
    /// отрицательными.
    /// </remarks>
    public readonly struct ResistedDamageInput
    {
        /// <summary>Собрать вход расчёта</summary>
        internal ResistedDamageInput(long damage, int resistTypedPercent, int resistAnyPercent)
        {
            Damage = damage;
            ResistTypedPercent = resistTypedPercent;
            ResistAnyPercent = resistAnyPercent;
        }

        /// <summary>Готовый урон ×100, усиления атакующего уже учтены: 25 единиц = 2500; не меньше 0</summary>
        public long Damage { get; }

        /// <summary>Сопротивление цели урону этого типа, целые проценты: 20 % = 20; меньше 0 — уязвимость</summary>
        public int ResistTypedPercent { get; }

        /// <summary>Сопротивление цели урону любого типа, целые проценты: 20 % = 20; меньше 0 — уязвимость</summary>
        public int ResistAnyPercent { get; }
    }
}
