using System;

namespace Vortex.BattleSystem.Examples.CombatMath.Model
{
    /// <summary>
    /// Множитель «1 + процент» из суммы процентов модификаторов: шкала и нижняя граница — общие для всех расчётов
    /// пакета. Самих сумм и округления здесь нет.
    /// </summary>
    internal static class PercentFactor
    {
        /// <summary>Единица множителя в целых процентах: 100 %</summary>
        internal const decimal One = 100m;

        /// <summary>Множитель в шкале <see cref="One"/>, не меньше 0</summary>
        /// <param name="percent">Целые проценты (20 % = 20); снижение — отрицательные</param>
        internal static decimal Of(decimal percent) => Math.Max(0m, One + percent);
    }
}
