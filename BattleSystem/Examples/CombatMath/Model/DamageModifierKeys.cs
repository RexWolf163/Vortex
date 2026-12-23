using System;

namespace Vortex.BattleSystem.Examples.CombatMath.Model
{
    /// <summary>
    /// Ключи модификаторов урона: усиление у атакующего и сопротивление у цели — для одного типа урона и для любого, а
    /// также множитель крита у атакующего.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Модификатор усиления и сопротивления — только процент, множителя крита — только прибавка. Величина
    /// модификатора — ×100: 20 % = 2000. Проценты и пункты — целые: величина, не кратная 100, — исключение
    /// расчёта.</item>
    /// <item>Ключ для типа строит этот класс: логики баффов строк не склеивают. Есть ли тип в списке настроек, здесь не
    /// проверяется: это делает самопроверка <see cref="DamageType"/>.</item>
    /// <item>Вклады одного ключа складываются, вклады разных ключей перемножает формула урона.</item>
    /// </list>
    /// </remarks>
    public static class DamageModifierKeys
    {
        /// <summary>
        /// Множитель крита у атакующего. Прибавка в процентных пунктах к базовому множителю настроек: 150 % и +40
        /// пунктов (4000) — 190 %. Читается только в расчёте урона с критом
        /// </summary>
        public const string CritMultiplier = "crit.damage";

        /// <summary>Усиление урона любого типа</summary>
        internal const string BoostAny = "damage.boost";

        /// <summary>Сопротивление урону любого типа</summary>
        internal const string ResistAny = "damage.resist";

        /// <summary>Ключ усиления урона у атакующего</summary>
        /// <param name="type">Тип урона; «Не определён» — усиление урона любого типа</param>
        /// <exception cref="ArgumentNullException">Тип не задан (<c>null</c>)</exception>
        public static string Boost(DamageType type) => ForType(BoostAny, type);

        /// <summary>Ключ сопротивления урону у цели</summary>
        /// <param name="type">Тип урона; «Не определён» — сопротивление урону любого типа</param>
        /// <exception cref="ArgumentNullException">Тип не задан (<c>null</c>)</exception>
        public static string Resist(DamageType type) => ForType(ResistAny, type);

        private static string ForType(string anyKey, DamageType type)
        {
            if (type is null)
                throw new ArgumentNullException(nameof(type),
                    $"[DamageModifierKeys] Ключ «{anyKey}»: тип урона — null. «Не определён» — это new DamageType().");
            return type.IsDefined ? $"{anyKey}.{type.Key}" : anyKey;
        }
    }
}
