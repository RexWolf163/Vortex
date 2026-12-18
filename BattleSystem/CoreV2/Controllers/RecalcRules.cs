using System;
using Vortex.BattleSystem.CoreV2.Model;
using Vortex.BattleSystem.CoreV2.Model.Enums;
using Vortex.BattleSystem.CoreV2.Settings;

namespace Vortex.BattleSystem.CoreV2.Controllers
{
    /// <summary>
    /// Правило сочетания базы производного, аддитивной суммы (шкала 10⁴) и произведения множителей (шкала 10⁶) в
    /// текущее значение по порядку проходов из настроек — одним округлением до шага цели (И-П5, отклонение О-3).
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>«сложение → умножение»: <c>(база·100 + аддитивная)·произведение</c>, шкала 10¹⁰;</item>
    /// <item>«умножение → сложение»: <c>база·произведение + аддитивная·10⁴</c>, шкала 10⁸ (отклонение О-69).</item>
    /// </list>
    /// Одна свёртка проходов (<see cref="Fold"/>) — и для пересчёта производного, и для точного итога метки в
    /// сведении накопителя. Нижней границы итога после аддитивного прохода нет (открытый вопрос синопсиса). Сбора
    /// модификаторов, сортировки множителей и записи в поле здесь нет. Переполнение — <see cref="OverflowException"/>.
    /// </remarks>
    internal static class RecalcRules
    {
        /// <summary>Шкала итога «сложение → умножение»: 10⁴ · 10⁶</summary>
        private const long AdditiveFirstScale = FixedPoint.WeightedScale * FixedPoint.ProductScale;

        /// <summary>Шкала итога «умножение → сложение»: 10² · 10⁶</summary>
        private const long MultiplicativeFirstScale = FixedPoint.Scale * FixedPoint.ProductScale;

        /// <summary>
        /// Текущее значение производного из базы и модификаторов
        /// </summary>
        /// <param name="primary">База ×100</param>
        /// <param name="additive">Аддитивная сумма в шкале 10⁴</param>
        /// <param name="product">Произведение множителей в шкале 10⁶</param>
        /// <param name="order">Порядок проходов</param>
        /// <param name="wholeUnits">Округлять до целых единиц</param>
        /// <returns>Текущее значение ×100</returns>
        /// <exception cref="OverflowException">Переполнение</exception>
        internal static int Combine(int primary, long additive, long product, ModifierOrder order, bool wholeUnits)
        {
            var value = Fold(primary, additive, product, order, out var scale);
            return FixedPoint.ToValue(value, scale, wholeUnits);
        }

        /// <summary>
        /// Свёртка проходов без округления: база, аддитивная сумма и произведение множителей в порядке проходов
        /// </summary>
        /// <param name="primary">База ×100 (у сведения — нечистая сумма метки ×100)</param>
        /// <param name="additive">Аддитивная сумма в шкале 10⁴</param>
        /// <param name="product">Произведение множителей в шкале 10⁶</param>
        /// <param name="order">Порядок проходов</param>
        /// <param name="scale">Шкала результата: «сложение → умножение» — 10¹⁰, «умножение → сложение» — 10⁸</param>
        /// <returns>Значение в шкале <paramref name="scale"/></returns>
        /// <exception cref="OverflowException">Переполнение</exception>
        internal static long Fold(long primary, long additive, long product, ModifierOrder order, out long scale)
        {
            if (order.First == ModifierPass.Additive)
            {
                scale = AdditiveFirstScale;
                return checked((primary * FixedPoint.Scale + additive) * product);
            }

            scale = MultiplicativeFirstScale;
            return checked(primary * product + additive * FixedPoint.WeightedScale);
        }
    }
}
