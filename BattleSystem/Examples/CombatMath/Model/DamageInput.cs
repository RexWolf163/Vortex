namespace Vortex.BattleSystem.Examples.CombatMath.Model
{
    /// <summary>
    /// Вход урона — числа одного расчёта, собранные операцией «урон» для формулы урона. Не хранится.
    /// </summary>
    /// <remarks>
    /// Показатель — в фиксированной точке ×100, все проценты — целые: 100 — это 100 %. Усиления и сопротивления — суммы
    /// вкладов и могут быть отрицательными; без цели оба сопротивления — 0.
    /// </remarks>
    public readonly struct DamageInput
    {
        /// <summary>Собрать вход расчёта</summary>
        internal DamageInput(long power, int multiplierPercent, int sharePercent, int critMultiplierPercent,
            int boostTypedPercent, int boostAnyPercent, int resistTypedPercent, int resistAnyPercent)
        {
            Power = power;
            MultiplierPercent = multiplierPercent;
            SharePercent = sharePercent;
            CritMultiplierPercent = critMultiplierPercent;
            BoostTypedPercent = boostTypedPercent;
            BoostAnyPercent = boostAnyPercent;
            ResistTypedPercent = resistTypedPercent;
            ResistAnyPercent = resistAnyPercent;
        }

        /// <summary>Показатель атакующего ×100: 25 единиц = 2500; не меньше 0</summary>
        public long Power { get; }

        /// <summary>Множитель способности, целые проценты: ×1,5 = 150; не меньше 0</summary>
        public int MultiplierPercent { get; }

        /// <summary>Доля обычной атаки, которую наносит удар, целые проценты: вся атака = 100; не меньше 0</summary>
        public int SharePercent { get; }

        /// <summary>
        /// Множитель крита вместе с прибавками атакующего, целые проценты: ×1,5 = 150; не меньше 100, без крита — 100
        /// </summary>
        public int CritMultiplierPercent { get; }

        /// <summary>Усиление урона этого типа у атакующего, целые проценты: 20 % = 20</summary>
        public int BoostTypedPercent { get; }

        /// <summary>Усиление урона любого типа у атакующего, целые проценты: 20 % = 20</summary>
        public int BoostAnyPercent { get; }

        /// <summary>Сопротивление цели урону этого типа, целые проценты: 20 % = 20; меньше 0 — уязвимость</summary>
        public int ResistTypedPercent { get; }

        /// <summary>Сопротивление цели урону любого типа, целые проценты: 20 % = 20; меньше 0 — уязвимость</summary>
        public int ResistAnyPercent { get; }
    }
}
