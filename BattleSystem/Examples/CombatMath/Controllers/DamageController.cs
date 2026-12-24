using System;
using Vortex.BattleSystem.Examples.CombatMath.Abstractions;
using Vortex.BattleSystem.Examples.CombatMath.Model;
using Vortex.BattleSystem.Examples.CombatMath.Settings;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.ImpactRules.Model;

namespace Vortex.BattleSystem.Examples.CombatMath.Controllers
{
    /// <summary>
    /// Расчёт урона и множителя крита в нём, готового урона по цели, доли урона; тип урона в списке настроек и его номер.
    /// Здоровье не снимает и кости не бросает.
    /// </summary>
    internal static class DamageController
    {
        /// <summary>Делитель доли: целые проценты (10²) и перевод урона ×100 в целые единицы (10²)</summary>
        private const decimal ShareDivisor = PercentFactor.One * FixedPoint.Scale;

        /// <summary>Наибольший ответ формулы в целых единицах, который умещается в число ×100</summary>
        private const long MaxDamage = long.MaxValue / FixedPoint.Scale;

        /// <summary>Множитель крита у обычного удара — единица шкалы процентов: урон не меняется</summary>
        private const int NoCritPercent = (int)PercentFactor.One;

        /// <summary>Урон ×100 с сопротивлениями цели; контракт — у операции шины</summary>
        internal static long GetDamage(ExamplePawn attacker, ExamplePawn target, string powerKey, int multiplierPercent,
            int sharePercent, bool isCritical, DamageType type)
        {
            if (target == null)
                throw new ArgumentNullException(nameof(target),
                    $"{nameof(GetDamage)}: цель не задана; урон без цели — отдельный вариант операции.");
            return Calculate(attacker, target, powerKey, multiplierPercent, sharePercent, isCritical, type);
        }

        /// <summary>Урон ×100 без цели; контракт — у операции шины</summary>
        internal static long GetDamage(ExamplePawn attacker, string powerKey, int multiplierPercent, int sharePercent,
            bool isCritical, DamageType type) =>
            Calculate(attacker, null, powerKey, multiplierPercent, sharePercent, isCritical, type);

        /// <summary>Доля урона ×100, вниз до целых единиц; контракт — у операции шины</summary>
        internal static long GetDamageShare(long damage, int sharePercent)
        {
            CombatMathSettingsController.Get(nameof(GetDamageShare));
            if (damage < 0)
                throw new ArgumentOutOfRangeException(nameof(damage), damage,
                    $"{nameof(GetDamageShare)}: урон меньше 0.");
            if (sharePercent < 0)
                throw new ArgumentOutOfRangeException(nameof(sharePercent), sharePercent,
                    $"{nameof(GetDamageShare)}: доля меньше 0.");

            try
            {
                return (long)(Math.Floor((decimal)damage * sharePercent / ShareDivisor) * FixedPoint.Scale);
            }
            catch (OverflowException exception)
            {
                throw new OverflowException(
                    $"{nameof(GetDamageShare)}: доля {sharePercent} % от урона {damage} вышла за предел числа.",
                    exception);
            }
        }

        /// <summary>Сопротивление пешки по одному ключу, целые проценты; контракт — у операции шины</summary>
        internal static int GetResistance(ExamplePawn pawn, DamageType type)
        {
            if (pawn == null)
                throw new ArgumentNullException(nameof(pawn), $"{nameof(GetResistance)}: пешка не задана.");
            return SumResistance(pawn, type, nameof(GetResistance));
        }

        /// <summary>Тип урона есть в списке настроек; контракт — у операции шины</summary>
        internal static bool HasDamageType(DamageType type)
        {
            if (type == null)
                throw new ArgumentNullException(nameof(type), $"{nameof(HasDamageType)}: тип урона не задан.");
            return CombatMathSettingsController.Get(nameof(HasDamageType)).HasDamageType(type.Key);
        }

        /// <summary>Номер типа урона в списке настроек, от 1; контракт — у операции шины</summary>
        internal static int GetDamageTypeNumber(DamageType type)
        {
            if (type == null)
                throw new ArgumentNullException(nameof(type), $"{nameof(GetDamageTypeNumber)}: тип урона не задан.");
            return RequireDamageType(CombatMathSettingsController.Get(nameof(GetDamageTypeNumber)), type,
                nameof(GetDamageTypeNumber), null);
        }

        /// <summary>Тип урона по номеру в списке настроек; контракт — у операции шины</summary>
        internal static DamageType GetDamageType(int number)
        {
            var settings = CombatMathSettingsController.Get(nameof(GetDamageType));
            var key = settings.FindDamageTypeKey(number);
            if (key == null)
                throw new ArgumentOutOfRangeException(nameof(number), number,
                    $"{nameof(GetDamageType)}: в списке настроек «Математика боя» нет типа урона с номером {number} — " +
                    $"допустимо от 1 до {settings.DamageTypeCount}.");
            return DamageType.FromListedKey(key);
        }

        /// <summary>Готовый урон ×100 после сопротивлений цели; контракт — у операции шины</summary>
        internal static long GetResistedDamage(ExamplePawn target, long damage, DamageType type)
        {
            if (target == null)
                throw new ArgumentNullException(nameof(target), $"{nameof(GetResistedDamage)}: цель не задана.");
            if (type == null)
                throw new ArgumentNullException(nameof(type),
                    $"{nameof(GetResistedDamage)}: пешка {target.Id}, тип урона не задан.");

            var settings = CombatMathSettingsController.Get(nameof(GetResistedDamage));
            if (damage < 0)
                throw new ArgumentOutOfRangeException(nameof(damage), damage,
                    $"{nameof(GetResistedDamage)}: пешка {target.Id}, урон меньше 0.");
            RequireDamageType(settings, type, nameof(GetResistedDamage), target);

            var input = new ResistedDamageInput(
                damage: damage,
                resistTypedPercent: SumResistance(target, type, nameof(GetResistedDamage)),
                resistAnyPercent: SumResistance(target, new DamageType(), nameof(GetResistedDamage)));

            var formula = settings.DamageFormula;
            return Ask(formula, () => formula.CalculateResisted(in input), () =>
                $"{nameof(GetResistedDamage)}: цель {target.Id}, готовый урон {damage}, тип урона «{type.Key}», " +
                $"формула {formula.GetType().Name}");
        }

        /// <summary>
        /// Общий расчёт обоих вариантов урона; цель <c>null</c> — урон без цели, сопротивления равны 0
        /// </summary>
        private static long Calculate(ExamplePawn attacker, ExamplePawn target, string powerKey, int multiplierPercent,
            int sharePercent, bool isCritical, DamageType type)
        {
            if (attacker == null)
                throw new ArgumentNullException(nameof(attacker), $"{nameof(GetDamage)}: атакующий не задан.");
            if (powerKey == null)
                throw new ArgumentNullException(nameof(powerKey),
                    $"{nameof(GetDamage)}: пешка {attacker.Id}, ключ параметра силы не задан.");
            if (type == null)
                throw new ArgumentNullException(nameof(type),
                    $"{nameof(GetDamage)}: пешка {attacker.Id}, тип урона не задан.");

            var settings = CombatMathSettingsController.Get(nameof(GetDamage));
            if (multiplierPercent < 0)
                throw new ArgumentOutOfRangeException(nameof(multiplierPercent), multiplierPercent,
                    $"{nameof(GetDamage)}: пешка {attacker.Id}, множитель меньше 0.");
            if (sharePercent < 0)
                throw new ArgumentOutOfRangeException(nameof(sharePercent), sharePercent,
                    $"{nameof(GetDamage)}: пешка {attacker.Id}, доля обычной атаки меньше 0.");
            RequireDamageType(settings, type, nameof(GetDamage), attacker);

            var input = new DamageInput(
                power: CharacteristicController.GetIndicator(attacker, powerKey, nameof(GetDamage)),
                multiplierPercent: multiplierPercent,
                sharePercent: sharePercent,
                critMultiplierPercent: isCritical ? CritMultiplier(attacker, settings) : NoCritPercent,
                boostTypedPercent: SumPercents(attacker, DamageModifierKeys.Boost(type)),
                boostAnyPercent: SumPercents(attacker, DamageModifierKeys.BoostAny),
                resistTypedPercent: target == null ? 0 : SumResistance(target, type, nameof(GetDamage)),
                resistAnyPercent: target == null ? 0 : SumResistance(target, new DamageType(), nameof(GetDamage)));

            var formula = settings.DamageFormula;
            return Ask(formula, () => formula.Calculate(in input), () =>
                $"{nameof(GetDamage)}: пешка {attacker.Id}, цель {target?.Id ?? "не задана"}, сила «{powerKey}», " +
                $"тип урона «{type.Key}», формула {formula.GetType().Name}");
        }

        /// <summary>
        /// Спросить формулу и проверить ответ — для обоих её правил: повторный вход и сбой формулы, ответ вне границ
        /// </summary>
        /// <param name="formula">Формула урона из настроек</param>
        /// <param name="calculate">Вызов правила; ответ — целые единицы</param>
        /// <param name="subject">Кто и о чём спрашивал — для текста отказа</param>
        /// <returns>Урон ×100</returns>
        private static long Ask(DamageFormula formula, Func<long> calculate, Func<string> subject)
        {
            long damage;
            try
            {
                using (RuleCallController.Enter(formula))
                    damage = calculate();
            }
            catch (Exception exception)
            {
                throw new InvalidOperationException($"{subject()} отказала: {exception.Message}", exception);
            }

            if (damage is < 0 or > MaxDamage)
                throw new InvalidOperationException(
                    $"{subject()} ответила уроном {damage} — допустимо от 0 до {MaxDamage}.");
            return damage * FixedPoint.Scale;
        }

        /// <summary>Определённый тип из списка настроек — условие любого расчёта урона</summary>
        /// <param name="settings">Настройки математики боя</param>
        /// <param name="type">Тип урона; не <c>null</c></param>
        /// <param name="operation">Имя операции — для текста отказа</param>
        /// <param name="pawn">Пешка расчёта — для текста отказа; <c>null</c> — операция без пешки</param>
        /// <returns>Номер типа в списке, от 1</returns>
        private static int RequireDamageType(CombatMathSettings settings, DamageType type, string operation,
            ExamplePawn pawn)
        {
            var number = settings.FindDamageType(type.Key);
            if (number > 0)
                return number;

            var place = pawn == null ? $"{operation}: " : $"{operation}: пешка {pawn.Id}, ";
            throw new ArgumentException(type.IsDefined
                ? $"{place}типа урона «{type.Key}» нет в списке настроек «Математика боя»."
                : $"{place}тип урона «Не определён» — его определяет вызывающая логика до обращения.", nameof(type));
        }

        /// <summary>
        /// Множитель крита в целых процентах: базовый из настроек плюс прибавки атакующего; не ниже общей границы
        /// </summary>
        private static int CritMultiplier(ExamplePawn attacker, CombatMathSettings settings)
        {
            var additions = ModifierSumController.SumPoints(attacker, DamageModifierKeys.CritMultiplier,
                nameof(GetDamage));
            try
            {
                return Math.Max(CombatMathSettings.MinCritMultiplierPercent,
                    checked(settings.CritMultiplierPercent + additions));
            }
            catch (OverflowException exception)
            {
                throw new OverflowException(
                    $"{nameof(GetDamage)}: пешка {attacker.Id}, множитель крита с прибавками " +
                    $"«{DamageModifierKeys.CritMultiplier}» вышел за предел числа.", exception);
            }
        }

        /// <summary>Сумма сопротивлений одного ключа; тип «Не определён» — сопротивление урону любого типа</summary>
        private static int SumResistance(ExamplePawn pawn, DamageType type, string operation) =>
            ModifierSumController.SumPercents(pawn, DamageModifierKeys.Resist(type), operation);

        private static int SumPercents(ExamplePawn pawn, string key) =>
            ModifierSumController.SumPercents(pawn, key, nameof(GetDamage));
    }
}
