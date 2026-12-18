using System;

namespace Vortex.BattleSystem.CoreV2.Model
{
    /// <summary>
    /// Записанный бросок шанса для отчёта: шанс, выпавшее значение и успех. Правило броска и источник случайности —
    /// в расчёте действия; здесь только запись. Не сохраняется.
    /// </summary>
    public readonly struct RollResult
    {
        /// <summary>Наибольший шанс ×100 (100 %)</summary>
        public const int MaxChance = 100 * FixedPoint.Scale;

        /// <summary>
        /// Шанс в диапазоне от 0 до <see cref="MaxChance"/> — одно место правила: его зовут запись броска и бросок
        /// шанса в расчёте до шага генератора
        /// </summary>
        /// <param name="chance">Шанс в процентах ×100</param>
        public static bool IsValidChance(int chance) => chance >= 0 && chance <= MaxChance;

        /// <summary>
        /// Запись броска
        /// </summary>
        /// <param name="chance">Шанс в процентах ×100, от 0 до <see cref="MaxChance"/></param>
        /// <param name="value">Выпавшее значение в процентах ×100</param>
        /// <param name="success">Бросок успешен</param>
        /// <exception cref="ArgumentOutOfRangeException">Шанс вне диапазона</exception>
        public RollResult(int chance, int value, bool success)
        {
            if (!IsValidChance(chance))
                throw new ArgumentOutOfRangeException(nameof(chance), chance, "Шанс вне диапазона 0…100 %.");
            Chance = chance;
            Value = value;
            Success = success;
        }

        /// <summary>Шанс в процентах ×100</summary>
        public int Chance { get; }

        /// <summary>Выпавшее значение в процентах ×100</summary>
        public int Value { get; }

        /// <summary>Бросок успешен</summary>
        public bool Success { get; }
    }
}
