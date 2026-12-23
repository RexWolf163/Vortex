using System;

namespace Vortex.BattleSystem.Examples.CombatMath.Abstractions
{
    /// <summary>
    /// Формула шанса уклонения — правило «удача цели, прибавки и поправка → шанс в целых процентах». Элемент слота
    /// настроек «Математика боя»; вызывает её только операция «шанс уклонения».
    /// </summary>
    /// <remarks>
    /// Формула считает только по входу: не бросает кости и ничего не записывает — тем же расчётом пользуется прогноз.
    /// Требования к классу — у <see cref="CombatRule"/>.
    /// </remarks>
    [Serializable]
    public abstract class DodgeChanceFormula : CombatRule
    {
        /// <summary>Конструктор наследника</summary>
        protected DodgeChanceFormula()
        {
        }

        /// <summary>Рассчитать шанс уклонения</summary>
        /// <param name="luck">Показатель удачи цели ×100: 12,5 = 1250; не меньше 0</param>
        /// <param name="additions">Сумма прибавок цели к уклонению, целые процентные пункты: +5 = 5</param>
        /// <param name="adjustment">Поправка способности, целые процентные пункты: −10 = −10</param>
        /// <returns>
        /// Шанс в целых процентах, округлённый вниз. Может быть меньше 0 и больше 100: края разбирает операция
        /// «проверка шанса»
        /// </returns>
        protected internal abstract int Calculate(long luck, int additions, int adjustment);
    }
}
