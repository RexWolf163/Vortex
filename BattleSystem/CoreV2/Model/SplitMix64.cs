using System;

namespace Vortex.BattleSystem.CoreV2.Model
{
    /// <summary>
    /// Правило генератора случайности расчёта — SplitMix64: шаг состояния и число в диапазоне. Состояние хранит
    /// контекст расчёта (поле <c>ulong</c>, зерно задаёт владелец, ноль допустим); здесь состояния нет. Итог одинаков на
    /// всех платформах.
    /// </summary>
    internal static class SplitMix64
    {
        /// <summary>
        /// Следующее значение; состояние продвигается на один шаг
        /// </summary>
        /// <param name="state">Состояние генератора</param>
        internal static ulong Next(ref ulong state)
        {
            unchecked
            {
                state += 0x9E3779B97F4A7C15;
                var z = state;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EB;
                return z ^ (z >> 31);
            }
        }

        /// <summary>
        /// Число от 0 до <paramref name="range"/> − 1: старшие 32 бита значения, умноженные на диапазон, со сдвигом.
        /// Смещение распределения не больше range/2³² — пренебрежимо для диапазонов системы. Каждый вызов тратит ровно
        /// одно значение генератора (без отбраковки): правка шанса не сдвигает последующие броски.
        /// </summary>
        /// <param name="state">Состояние генератора</param>
        /// <param name="range">Размер диапазона, больше 0</param>
        /// <exception cref="ArgumentOutOfRangeException">Диапазон равен 0</exception>
        internal static uint NextBelow(ref ulong state, uint range)
        {
            if (range == 0)
                throw new ArgumentOutOfRangeException(nameof(range), range, "Диапазон должен быть больше 0.");
            return (uint)(((ulong)(uint)(Next(ref state) >> 32) * range) >> 32);
        }
    }
}
