using System;
using Vortex.BattleSystem.Examples.CombatMath.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Model
{
    /// <summary>
    /// Параметры урона удара: ключ силы, тип урона и множитель. Не хранятся — их называет логика удара, когда спросят.
    /// Значение по умолчанию (<c>default</c>) не заполнено и для расчёта не годится.
    /// </summary>
    public readonly struct HitMeasure
    {
        /// <summary>Параметры урона</summary>
        /// <param name="powerKey">Ключ параметра силы</param>
        /// <param name="damageType">Тип урона; «Не определён» — исключение</param>
        /// <param name="multiplierPercent">Множитель, целые проценты: 100 = ×1</param>
        /// <exception cref="ArgumentException">
        /// Ключ силы пуст, типа урона нет, он не определён, или множитель меньше 0
        /// </exception>
        public HitMeasure(string powerKey, DamageType damageType, int multiplierPercent)
        {
            Require(GetPowerKeyProblem(powerKey), nameof(powerKey));
            Require(GetDamageTypeProblem(damageType), nameof(damageType));
            Require(GetMultiplierProblem(multiplierPercent), nameof(multiplierPercent));
            PowerKey = powerKey;
            DamageType = damageType;
            MultiplierPercent = multiplierPercent;
        }

        /// <summary>Ключ параметра силы</summary>
        public string PowerKey { get; }

        /// <summary>Тип урона</summary>
        public DamageType DamageType { get; }

        /// <summary>Множитель, целые проценты: 100 = ×1</summary>
        public int MultiplierPercent { get; }

        /// <summary>Чем негоден ключ силы; null — годен</summary>
        /// <param name="powerKey">Ключ параметра силы</param>
        private static string GetPowerKeyProblem(string powerKey) =>
            string.IsNullOrEmpty(powerKey) ? "Ключ силы пуст." : null;

        /// <summary>Чем негоден тип урона; null — годен</summary>
        /// <param name="damageType">Тип урона; null — негоден</param>
        internal static string GetDamageTypeProblem(DamageType damageType) =>
            damageType is { IsDefined: true } ? null : "Тип урона не определён.";

        /// <summary>Чем негоден множитель; null — годен</summary>
        /// <param name="multiplierPercent">Множитель, целые проценты</param>
        internal static string GetMultiplierProblem(int multiplierPercent) =>
            multiplierPercent >= 0 ? null : $"Множитель силы, %: {multiplierPercent}, а нужно не меньше 0.";

        private static void Require(string problem, string parameter)
        {
            if (problem != null)
                throw new ArgumentException($"Параметры урона. {problem}", parameter);
        }
    }
}
