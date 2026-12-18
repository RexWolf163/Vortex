using System;
using System.Collections.Generic;
using Vortex.BattleSystem.CoreV2.Model;
using Vortex.BattleSystem.CoreV2.Model.Enums;
using Vortex.BattleSystem.CoreV2.Settings;

namespace Vortex.BattleSystem.CoreV2.Controllers
{
    /// <summary>
    /// Правила сведения накопителя одного поля (ТЗ 1.1, 2.2; И-П3, И-П4, И-П5; отклонения О-3, О-51, О-52): перечень
    /// меток в порядке первого появления, точный итог метки (нечистая сумма → коррекции метки и «всех» в порядке
    /// проходов из настроек → отмена обнуляет нечистую часть → плюс чистые), приращение поля одним округлением суммы
    /// точных итогов; чтение сумм метки для реакций update (щит, О-21).
    /// </summary>
    /// <remarks>
    /// Точный итог метки — во внутренней шкале <see cref="ExactScale"/> (10¹⁰), без округления. Итог для отчёта
    /// (<see cref="FrameOutcome.Result"/>) округляется до 0,01 отдельно и может разойтись с изменением поля на ±0,01.
    /// Списки накопителя не переставляются (их читает отчёт); множители — копией в заимствованный буфер. Записи в
    /// модели, построения итогов кадра и цикла по накопителям кадра здесь нет — это закрытие кадра (итерация 8).
    /// Переполнение — <see cref="OverflowException"/>. Ядро однопоточно: операции не потокобезопасны.
    /// </remarks>
    public static class SettlementRules
    {
        /// <summary>Внутренняя шкала точного итога метки: 10⁴ · 10⁶</summary>
        internal const long ExactScale = FixedPoint.WeightedScale * FixedPoint.ProductScale;

        /// <summary>Множитель перевода значения ×100 в шкалу <see cref="ExactScale"/></summary>
        private const long ValueToExact = ExactScale / FixedPoint.Scale;

        /// <summary>
        /// Суммы вкладов метки, накопленные к моменту чтения: нечистых и чистых ×100. Коррекции, поступившие до чтения,
        /// логика видит поштучно (<see cref="FieldAccumulator.GetCorrection"/>); поступающих после — не видит (ТЗ 1.1)
        /// </summary>
        /// <param name="acc">Накопитель поля</param>
        /// <param name="tag">Метка</param>
        /// <param name="raw">Сумма нечистых вкладов метки ×100</param>
        /// <param name="clean">Сумма чистых вкладов метки ×100</param>
        /// <exception cref="ArgumentException">Пустая метка</exception>
        /// <exception cref="OverflowException">Переполнение</exception>
        public static void SumTag(this FieldAccumulator acc, string tag, out long raw, out long clean)
        {
            if (string.IsNullOrEmpty(tag))
                throw new ArgumentException("Метка не задана.", nameof(tag));
            raw = 0;
            clean = 0;
            var count = acc.ContributionCount;
            for (var i = 0; i < count; i++)
            {
                var contribution = acc.GetContribution(i);
                if (!string.Equals(contribution.Tag, tag, StringComparison.Ordinal))
                    continue;
                if (contribution.Clean)
                    clean = checked(clean + contribution.Amount);
                else
                    raw = checked(raw + contribution.Amount);
            }
        }

        /// <summary>
        /// Номер следующего вклада, метка которого встречается впервые (порядок первого появления, О-52)
        /// </summary>
        /// <param name="acc">Накопитель поля</param>
        /// <param name="from">С какого номера вклада искать</param>
        /// <returns>Номер вклада; −1 — меток больше нет</returns>
        internal static int NextTagStart(FieldAccumulator acc, int from)
        {
            var count = acc.ContributionCount;
            for (var i = from; i < count; i++)
            {
                var tag = acc.GetContribution(i).Tag;
                var seen = false;
                for (var j = 0; j < i; j++)
                {
                    if (!string.Equals(acc.GetContribution(j).Tag, tag, StringComparison.Ordinal))
                        continue;
                    seen = true;
                    break;
                }

                if (!seen)
                    return i;
            }

            return -1;
        }

        /// <summary>
        /// Точный итог метки во внутренней шкале <see cref="ExactScale"/>: нечистая сумма с коррекциями метки и «всех»
        /// в порядке проходов, обнулённая отменой, плюс чистые вклады
        /// </summary>
        /// <param name="acc">Накопитель поля</param>
        /// <param name="tag">Метка</param>
        /// <param name="order">Порядок проходов</param>
        /// <param name="multipliers">Заимствованный буфер множителей; очищается и заполняется операцией</param>
        /// <param name="raw">Сырая сумма всех вкладов метки (нечистых и чистых) ×100</param>
        /// <param name="exact">Точный итог метки в шкале <see cref="ExactScale"/></param>
        /// <param name="cancelled">Метка отменена</param>
        /// <exception cref="OverflowException">Переполнение</exception>
        internal static void SettleTag(FieldAccumulator acc, string tag, ModifierOrder order, List<long> multipliers,
            out long raw, out long exact, out bool cancelled)
        {
            acc.SumTag(tag, out var dirty, out var clean);
            raw = checked(dirty + clean);

            multipliers.Clear();
            long additive = 0;
            cancelled = false;
            var count = acc.CorrectionCount;
            for (var i = 0; i < count; i++)
            {
                var correction = acc.GetCorrection(i);
                if (!correction.AllTags && !string.Equals(correction.Tag, tag, StringComparison.Ordinal))
                    continue;
                switch (correction.Type)
                {
                    case CorrectionType.Additive:
                        additive = checked(additive + FixedPoint.Weighted(correction.Value, correction.Coefficient));
                        break;
                    case CorrectionType.Multiplicative:
                        multipliers.Add(FixedPoint.Multiplier(correction.Value, correction.Coefficient));
                        break;
                    case CorrectionType.Cancel:
                        cancelled = true;
                        break;
                    default:
                        throw new InvalidOperationException($"Неизвестный тип коррекции «{correction.Type}».");
                }
            }

            long corrected = 0;
            if (!cancelled)
            {
                var product = MultiplierFold.Fold(multipliers);
                var folded = RecalcRules.Fold(dirty, additive, product, order, out var scale);
                corrected = checked(folded * (ExactScale / scale));
            }

            exact = checked(corrected + clean * ValueToExact);
        }

        /// <summary>
        /// Приращение поля из суммы точных итогов всех меток — одним округлением до шага цели (И-П5)
        /// </summary>
        /// <param name="exactSum">Сумма точных итогов меток в шкале <see cref="ExactScale"/></param>
        /// <param name="wholeUnits">Поле в целых единицах</param>
        /// <returns>Приращение ×100</returns>
        /// <exception cref="OverflowException">Переполнение</exception>
        internal static int ToDelta(long exactSum, bool wholeUnits) =>
            FixedPoint.ToValue(exactSum, ExactScale, wholeUnits);

        /// <summary>
        /// Итог метки для отчёта кадра — ×100, округлён до 0,01 (расхождение с изменением поля — до ±0,01)
        /// </summary>
        /// <param name="exact">Точный итог метки в шкале <see cref="ExactScale"/></param>
        internal static long ToShownResult(long exact) => FixedPoint.ToValue(exact, ExactScale, false);
    }
}
