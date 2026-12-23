using System.Globalization;
using Vortex.BattleSystem.ImpactRules.Model;

namespace Vortex.BattleSystem.Examples.CombatMath.Logics
{
    /// <summary>
    /// Показ коэффициента ×100 дробью в описаниях комплектных формул: 10 — «0.1».
    /// </summary>
    internal static class CoefficientText
    {
        /// <summary>Коэффициент дробью, с точкой при любом языке системы</summary>
        /// <param name="coefficient">Коэффициент ×100</param>
        internal static string Of(int coefficient) =>
            ((decimal)coefficient / FixedPoint.Scale).ToString("0.##", CultureInfo.InvariantCulture);
    }
}
