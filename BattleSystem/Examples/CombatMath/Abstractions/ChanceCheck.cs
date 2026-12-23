using System;

namespace Vortex.BattleSystem.Examples.CombatMath.Abstractions
{
    /// <summary>
    /// Проверка шанса — правило «процент → да или нет» одним броском боя. Элемент слота настроек «Математика боя»;
    /// вызывает её только операция «проверка шанса».
    /// </summary>
    /// <remarks>
    /// Единственное правило пакета, которое бросает. Бросок приходит аргументом: к бою правило само не обращается.
    /// Требования к классу — у <see cref="CombatRule"/>.
    /// </remarks>
    [Serializable]
    public abstract class ChanceCheck : CombatRule
    {
        /// <summary>Конструктор наследника</summary>
        protected ChanceCheck()
        {
        }

        /// <summary>Проверить шанс</summary>
        /// <param name="percent">
        /// Шанс в целых процентах (не ×100), от 1 до 99: шанс 0 и ниже или 100 и выше операция решает без броска
        /// </param>
        /// <param name="roll">
        /// Бросок боя: вход и результат — как у логики броска, выбранной в настройках боя. Вызывается ровно один раз:
        /// бросок сдвигает генератор боя и попадает в журнал бросков
        /// </param>
        /// <returns><c>true</c> — «да»</returns>
        protected internal abstract bool Check(int percent, Func<byte[], byte> roll);
    }
}
