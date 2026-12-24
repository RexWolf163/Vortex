using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.CombatMath.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Controllers;
using Vortex.BattleSystem.ImpactRules.Model;

namespace Vortex.BattleSystem.Examples.CombatMath.Controllers
{
    /// <summary>
    /// Расчёт характеристики пешки (чистая база, сведённая с модификаторами параметра) и показателя (игровое значение
    /// вместе со значением в моменте), их общее округление и нижняя граница. В пешку ничего не записывает.
    /// </summary>
    internal static class CharacteristicController
    {
        /// <summary>Характеристика ×100 от чистой базы; контракт — у операции шины</summary>
        internal static long GetCharacteristic(ExamplePawn pawn, string parameterKey)
        {
            if (pawn == null)
                throw new ArgumentNullException(nameof(pawn), $"{nameof(GetCharacteristic)}: пешка не задана.");
            if (parameterKey == null)
                throw new ArgumentNullException(nameof(parameterKey),
                    $"{nameof(GetCharacteristic)}: пешка {pawn.Id}, ключ параметра не задан.");
            CombatMathSettingsController.Get(nameof(GetCharacteristic));

            var parameter = GetParameter(pawn, parameterKey, nameof(GetCharacteristic));
            if (!IsCharacteristic(parameter))
                throw new ArgumentException(
                    $"{nameof(GetCharacteristic)}: пешка {pawn.Id}, параметр «{parameterKey}» — ресурс или отсчёт хода, " +
                    "характеристика для него не считается.", nameof(parameterKey));

            var (additions, percents) =
                ModifierSumController.Sum(pawn, parameterKey, nameof(GetCharacteristic));
            try
            {
                return Round(
                    ((decimal)parameter.PureInFrame() + additions) * PercentFactor.Of(percents) / PercentFactor.One,
                    parameter);
            }
            catch (OverflowException exception)
            {
                throw OutOfRange(pawn, parameterKey, nameof(GetCharacteristic), exception);
            }
        }

        /// <summary>Ключи характеристик пешки в порядке её карты параметров; контракт — у операции шины</summary>
        internal static IReadOnlyList<string> GetCharacteristicKeys(ExamplePawn pawn)
        {
            if (pawn == null)
                throw new ArgumentNullException(nameof(pawn), $"{nameof(GetCharacteristicKeys)}: пешка не задана.");

            var keys = new List<string>(pawn.Parameters.Count);
            foreach (var parameter in pawn.Parameters)
                if (IsCharacteristic(parameter))
                    keys.Add(parameter.Definition.Key);
            return keys;
        }

        /// <summary>
        /// Для параметра считается характеристика: он не ресурс и не отсчёт хода. Отсчёт хода в карте параметров —
        /// обычный, по виду его от характеристик не отличить, поэтому он назван ключом
        /// </summary>
        private static bool IsCharacteristic(Parameter parameter) =>
            !parameter.Definition.IsResource &&
            !string.Equals(parameter.Definition.Key, ExampleParameterKeys.Countdown, StringComparison.Ordinal);

        /// <summary>
        /// Показатель ×100 — игровое значение параметра с накопителем кадра плюс значение в моменте; не меньше 0
        /// </summary>
        /// <param name="pawn">Пешка</param>
        /// <param name="parameterKey">Ключ параметра, у которого есть значение в моменте</param>
        /// <param name="operation">Имя операции — для текста отказа</param>
        /// <exception cref="ArgumentException">У параметра нет значения в моменте или нет самого параметра</exception>
        internal static long GetIndicator(ExamplePawn pawn, string parameterKey, string operation)
        {
            var parameter = GetParameter(pawn, parameterKey, operation);
            long moment;
            try
            {
                moment = pawn.GetMoment(parameterKey);
            }
            catch (KeyNotFoundException exception)
            {
                throw new ArgumentException(
                    $"{operation}: пешка {pawn.Id}, у параметра «{parameterKey}» нет значения в моменте — в расчёте он " +
                    "не участвует.", nameof(parameterKey), exception);
            }

            try
            {
                return Round((decimal)parameter.ValueInFrame() + moment, parameter);
            }
            catch (OverflowException exception)
            {
                throw OutOfRange(pawn, parameterKey, operation, exception);
            }
        }

        private static OverflowException OutOfRange(ExamplePawn pawn, string parameterKey, string operation,
            OverflowException exception) =>
            new($"{operation}: пешка {pawn.Id}, значение параметра «{parameterKey}» вышло за предел числа.", exception);

        private static Parameter GetParameter(ExamplePawn pawn, string parameterKey, string operation) =>
            pawn.TryGetParameter(parameterKey, out var parameter)
                ? parameter
                : throw new ArgumentException($"{operation}: у пешки {pawn.Id} нет параметра «{parameterKey}».",
                    nameof(parameterKey));

        /// <summary>
        /// Значение ×100 вниз: у целого параметра — до целых единиц, у прочих — до 0,01; меньше 0 — 0
        /// </summary>
        private static long Round(decimal value, Parameter parameter)
        {
            if (value <= 0)
                return 0;
            return parameter.Definition.WholeUnits
                ? (long)(Math.Floor(value / FixedPoint.Scale) * FixedPoint.Scale)
                : (long)Math.Floor(value);
        }
    }
}
