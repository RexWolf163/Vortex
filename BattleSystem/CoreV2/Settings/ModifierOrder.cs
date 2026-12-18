using System;
using Vortex.BattleSystem.CoreV2.Model.Enums;

namespace Vortex.BattleSystem.CoreV2.Settings
{
    /// <summary>
    /// Рабочая копия порядка проходов модификаторов (область параметров): первый и второй проход — каждый тип ровно
    /// один раз. Неизменяема; строит владелец расчёта один раз и передаёт в расчёт.
    /// </summary>
    /// <remarks>
    /// Предикаты корректности порядка (длина, известность прохода, различие) — общие для сборки рабочей копии и
    /// самопроверки ассета настроек (отклонение О-74): одно правило в одном месте.
    /// </remarks>
    public sealed class ModifierOrder
    {
        /// <summary>
        /// Порядок проходов
        /// </summary>
        /// <param name="first">Первый проход</param>
        /// <param name="second">Второй проход</param>
        /// <exception cref="ArgumentException">Проходы совпадают</exception>
        internal ModifierOrder(ModifierPass first, ModifierPass second)
        {
            if (!AreDistinct(first, second))
                throw new ArgumentException("Порядок проходов модификаторов: каждый проход должен стоять ровно один раз.");
            First = first;
            Second = second;
        }

        /// <summary>Длина порядка годна: ровно два прохода — каждый тип модификатора ровно один раз</summary>
        /// <param name="count">Число проходов в порядке</param>
        internal static bool IsValidLength(int count) => count == 2;

        /// <summary>Проход — известное значение перечисления</summary>
        /// <param name="pass">Проход</param>
        internal static bool IsKnownPass(ModifierPass pass) => Enum.IsDefined(typeof(ModifierPass), pass);

        /// <summary>Проходы различны</summary>
        /// <param name="first">Первый проход</param>
        /// <param name="second">Второй проход</param>
        internal static bool AreDistinct(ModifierPass first, ModifierPass second) => first != second;

        /// <summary>Первый проход</summary>
        public ModifierPass First { get; }

        /// <summary>Второй проход</summary>
        public ModifierPass Second { get; }
    }
}
