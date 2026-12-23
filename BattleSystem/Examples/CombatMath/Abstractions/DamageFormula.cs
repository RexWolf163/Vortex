using System;
using Vortex.BattleSystem.Examples.CombatMath.Model;

namespace Vortex.BattleSystem.Examples.CombatMath.Abstractions
{
    /// <summary>
    /// Формула урона — правило «вход урона → величина урона». Элемент слота настроек «Математика боя»; вызывает её
    /// только операция «урон».
    /// </summary>
    /// <remarks>
    /// Формула считает только по входу: не бросает кости и ничего не записывает — тем же расчётом пользуется прогноз.
    /// Требования к классу — у <see cref="CombatRule"/>.
    /// </remarks>
    [Serializable]
    public abstract class DamageFormula : CombatRule
    {
        /// <summary>Конструктор наследника</summary>
        protected DamageFormula()
        {
        }

        /// <summary>Рассчитать урон</summary>
        /// <param name="input">Числа расчёта; единицы — у каждого свойства</param>
        /// <returns>
        /// Урон в целых единицах (не ×100), округлённый вниз от точного результата; от 0 до <c>long.MaxValue / 100</c>.
        /// Ответ вне этих границ — нарушение контракта: операция отвечает исключением
        /// </returns>
        protected internal abstract long Calculate(in DamageInput input);
    }
}
