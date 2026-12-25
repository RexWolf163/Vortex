using System;
using Vortex.BattleSystem.Examples.Character.Abstractions;
using Vortex.BattleSystem.Examples.Character.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Model;

namespace Vortex.BattleSystem.Examples.Character.Controllers
{
    /// <summary>
    /// Расчёт характеристики по её росту, уровню и формуле: вызывает формулу, проверяет её ответ, умножает на
    /// коэффициент и переводит в фиксированную точку ×100. Чей это рост, расчёт не знает. Один расчёт и для игры, и для
    /// показа в редакторе.
    /// </summary>
    internal static class CharacterGrowthController
    {
        /// <summary>Наименьший максимум здоровья, целые единицы</summary>
        private const int MinHealth = 1;

        /// <summary>Наименьшее значение остальных характеристик, целые единицы</summary>
        private const int MinCharacteristic = 0;

        /// <summary>Наименьшее значение характеристики, целые единицы; ключ уже проверен</summary>
        /// <param name="key">Ключ характеристики</param>
        internal static int GetMinimum(string key) =>
            key == ExampleParameterKeys.HpMax ? MinHealth : MinCharacteristic;

        /// <summary>Значение характеристики на уровне</summary>
        /// <param name="growth">Рост характеристики</param>
        /// <param name="key">Ключ характеристики: по нему выбирается наименьший допустимый ответ</param>
        /// <param name="level">Уровень, не меньше 1</param>
        /// <param name="formula">Формула роста</param>
        /// <param name="coefficient">На что умножить ответ формулы: сколько даёт единица характеристики</param>
        /// <param name="characterName">Имя для текста исключения</param>
        /// <returns>Значение ×100</returns>
        /// <exception cref="InvalidOperationException">Ответ формулы меньше допустимого</exception>
        /// <exception cref="OverflowException">Значение не уместилось в число</exception>
        internal static long Calculate(CharacterGrowth growth, string key, int level, GrowthFormula formula,
            int coefficient, string characterName)
        {
            var minimum = GetMinimum(key);
            try
            {
                var value = formula.Calculate(growth.K, growth.LevelBonus, level);
                if (value < minimum)
                    throw new InvalidOperationException(
                        $"Персонаж {characterName}, характеристика «{key}», уровень {level}: формула роста вернула " +
                        $"{value} — меньше {minimum}.");
                return checked(value * coefficient * FixedPoint.Scale);
            }
            catch (OverflowException exception)
            {
                throw new OverflowException(
                    $"Персонаж {characterName}, характеристика «{key}», уровень {level}: значение не уместилось в " +
                    $"число (K {growth.K}, бонус за уровень {growth.LevelBonus}, коэффициент {coefficient}).",
                    exception);
            }
        }
    }
}
