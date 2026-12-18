using System;

namespace Vortex.BattleSystem.CoreV2.Model
{
    /// <summary>
    /// Правила целочисленной арифметики фиксированной точки системы. Все значения системы (сила, значения параметров,
    /// вклады, коррекции) хранятся целыми со шкалой <see cref="Scale"/> (×100): 1,25 хранится как 125. Дробей с
    /// плавающей точкой в расчёте нет — итог одинаков на всех платформах.
    /// </summary>
    /// <remarks>
    /// Шкалы:
    /// <list type="bullet">
    /// <item><see cref="Scale"/> (×100) — хранимое значение;</item>
    /// <item><see cref="WeightedScale"/> (×10⁴) — значение ×100, умноженное на коэффициент ×100 (взвешенная величина);</item>
    /// <item><see cref="ProductScale"/> (×10⁶) — внутренняя шкала множителей и их произведения.</item>
    /// </list>
    /// Округление — половина от нуля, только целочисленно и только там, где вызывающий его явно запросил. Правило
    /// «округление один раз» (И-П5): промежуточные величины держатся во внутренних шкалах, к шагу цели значение
    /// приводится одним вызовом <see cref="ToValue"/>. Нормализация произведения множителей к шкале 10⁶ — единственное
    /// промежуточное отсечение (точность 10⁻⁶, на четыре порядка мельче точности системы).
    /// Все операции выполняются с проверкой переполнения: переполнение — <see cref="OverflowException"/> (FailFast).
    /// Здесь нет цикла по множителям, порядка проходов и сортировки — это правила сведения и пересчёта.
    /// </remarks>
    public static class FixedPoint
    {
        /// <summary>Шкала хранимых значений: 100 = 1,00</summary>
        public const int Scale = 100;

        /// <summary>Шкала взвешенной величины: значение ×100, умноженное на коэффициент ×100</summary>
        public const long WeightedScale = 10_000;

        /// <summary>Внутренняя шкала множителей и их произведения: 1 000 000 = множитель 1</summary>
        public const long ProductScale = 1_000_000;

        /// <summary>Нейтральное произведение множителей (множитель 1) во внутренней шкале</summary>
        public const long IdentityProduct = ProductScale;

        /// <summary>
        /// Частное с округлением половины от нуля: 2,5 → 3, −2,5 → −3, 2,4 → 2. Симметрично для знака.
        /// </summary>
        /// <param name="value">Делимое</param>
        /// <param name="divisor">Делитель, строго больше 0</param>
        /// <exception cref="ArgumentOutOfRangeException">Делитель не больше 0</exception>
        public static long DivRound(long value, long divisor)
        {
            if (divisor <= 0)
                throw new ArgumentOutOfRangeException(nameof(divisor), divisor, "Делитель должен быть больше 0.");
            var quotient = value / divisor;
            var remainder = value % divisor;
            // |остаток| < делителя, поэтому 2·|остаток| не переполняется при делителях системы
            return checked(2 * Math.Abs(remainder) >= divisor ? quotient + Math.Sign(value) : quotient);
        }

        /// <summary>
        /// Величина ×100, взвешенная коэффициентом ×100 (например, силой баффа), — точно, без округления, в шкале
        /// <see cref="WeightedScale"/> (×10⁴). Применение: аддитивный вклад «величина × коэффициент».
        /// </summary>
        /// <param name="amount">Величина ×100</param>
        /// <param name="coefficient">Коэффициент ×100 (100 = 1)</param>
        public static long Weighted(int amount, int coefficient) => checked((long)amount * coefficient);

        /// <summary>
        /// Множитель «1 + процент × коэффициент» — точно, во внутренней шкале <see cref="ProductScale"/> (×10⁶).
        /// Процент ×100: 20 % хранится как 2000; коэффициент ×100: 1 хранится как 100. Пример: 20 % при коэффициенте 1 →
        /// 1 000 000 + 2000 × 100 = 1 200 000 (множитель 1,2). Нижняя граница множителя здесь не ограничивается — это
        /// правило сведения.
        /// </summary>
        /// <param name="percent">Процент ×100</param>
        /// <param name="coefficient">Коэффициент ×100 (100 = 1)</param>
        public static long Multiplier(int percent, int coefficient) =>
            checked(ProductScale + (long)percent * coefficient);

        /// <summary>
        /// Произведение множителей, умноженное на очередной множитель и нормализованное обратно к шкале
        /// <see cref="ProductScale"/> (округление половины от нуля на уровне 10⁻⁶). Итог от порядка множителей не
        /// зависит, только если вызывающий подаёт их в каноническом порядке.
        /// </summary>
        /// <param name="product">Текущее произведение в шкале 10⁶ (начальное — <see cref="IdentityProduct"/>)</param>
        /// <param name="multiplier">Множитель в шкале 10⁶</param>
        public static long MultiplyProduct(long product, long multiplier) =>
            DivRound(checked(product * multiplier), ProductScale);

        /// <summary>
        /// Приведение величины из внутренней шкалы к хранимому значению ×100 одним округлением (половина от нуля): до
        /// шага 0,01 или, для полей в целых единицах, сразу до шага 1 (без двойного округления).
        /// </summary>
        /// <param name="value">Величина во внутренней шкале</param>
        /// <param name="valueScale">Шкала величины — кратна <see cref="Scale"/> и не меньше её (например, 10⁴, 10⁸, 10¹⁰)</param>
        /// <param name="wholeUnits">Округлять до целых единиц</param>
        /// <returns>Значение ×100</returns>
        /// <exception cref="ArgumentOutOfRangeException">Шкала не кратна ×100 или меньше её</exception>
        public static int ToValue(long value, long valueScale, bool wholeUnits)
        {
            if (valueScale < Scale || valueScale % Scale != 0)
                throw new ArgumentOutOfRangeException(nameof(valueScale), valueScale,
                    "Шкала величины должна быть кратна 100 и не меньше 100.");
            var rounded = DivRound(value, wholeUnits ? valueScale : valueScale / Scale);
            return checked((int)(wholeUnits ? rounded * Scale : rounded));
        }
    }
}
