using System;

namespace Vortex.BattleSystem.Examples.CombatMath.Abstractions
{
    /// <summary>
    /// Формула шанса крита — правило «удача атакующего, прибавки и поправка → шанс в целых процентах». Элемент слота
    /// настроек «Математика боя»; вызывает её только операция «шанс крита».
    /// </summary>
    /// <remarks>
    /// Формула считает только по входу: не бросает кости и ничего не записывает — тем же расчётом пользуется прогноз.
    /// Требования к классу — у <see cref="CombatRule"/>.
    /// </remarks>
    [Serializable]
    public abstract class CritChanceFormula : CombatRule
    {
        /// <summary>Конструктор наследника</summary>
        protected CritChanceFormula()
        {
        }

        /// <summary>Рассчитать шанс крита</summary>
        /// <param name="luck">Показатель удачи атакующего ×100: 12,5 = 1250; не меньше 0</param>
        /// <param name="additions">Сумма прибавок атакующего к шансу крита, целые процентные пункты: +5 = 5</param>
        /// <param name="adjustment">Поправка способности, целые процентные пункты: −10 = −10</param>
        /// <returns>
        /// Шанс в целых процентах, округлённый вниз. Может быть меньше 0 и больше 100: края разбирает операция
        /// «проверка шанса»
        /// </returns>
        protected internal abstract int Calculate(long luck, int additions, int adjustment);
    }
}
