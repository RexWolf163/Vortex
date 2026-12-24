using System;
using Vortex.BattleSystem.Examples.CombatMath.Model;

namespace Vortex.BattleSystem.Examples.CombatMath.Abstractions
{
    /// <summary>
    /// Формула урона — правило «вход урона → величина урона» и правило защиты цели для уже посчитанного урона. Элемент
    /// слота настроек «Математика боя»; вызывают её только операции «урон» и «готовый урон по цели».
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

        /// <summary>
        /// Рассчитать, сколько останется от готового урона после защиты цели. Сопротивления действуют по тому же правилу,
        /// что в <see cref="Calculate"/>; остальное в готовом уроне уже учтено
        /// </summary>
        /// <param name="input">Числа расчёта: урон на входе — ×100, проценты — целые</param>
        /// <returns>
        /// Урон в целых единицах (не ×100, в отличие от входа), округлённый вниз; от 0 до <c>long.MaxValue / 100</c>.
        /// Ответ вне этих границ — нарушение контракта: операция отвечает исключением
        /// </returns>
        protected internal abstract long CalculateResisted(in ResistedDamageInput input);
    }
}
