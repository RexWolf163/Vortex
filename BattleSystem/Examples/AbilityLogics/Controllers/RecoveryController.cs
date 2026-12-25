using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.CombatMath.Bus;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Controllers;
using Vortex.BattleSystem.ImpactRules.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Controllers
{
    /// <summary>
    /// Величины восстановления: доля максимума, вампиризм, мана за убийство. Все ×100, вниз до целых единиц, не меньше 0.
    /// Только считает: кому и когда их записать, решает логика.
    /// </summary>
    /// <remarks>
    /// Проба бьёт всех возможных целей случайного вида, поэтому результат ударов по ним умножается на долю вида: сколько
    /// целей возьмёт бой из скольких. В бою долей нет, и расчёт тот же.
    /// </remarks>
    internal static class RecoveryController
    {
        /// <summary>Наименьшая доля, целые проценты</summary>
        internal const int MinPercent = 1;

        /// <summary>Наибольшая доля максимума, целые проценты</summary>
        internal const int MaxPercent = 100;

        /// <summary>Доля максимума параметра, без модификаторов лечения</summary>
        /// <param name="pawn">Пешка</param>
        /// <param name="maximumKey">Ключ параметра-максимума</param>
        /// <param name="percent">
        /// Целые проценты от <see cref="MinPercent"/> до <see cref="MaxPercent"/> — границы сверяет состав способности
        /// </param>
        internal static long GetShare(ExamplePawn pawn, string maximumKey, int percent) =>
            RoundDown(checked(Math.Max(0, pawn.GetParameter(maximumKey).ValueInFrame()) * percent), 100);

        /// <summary>Доля максимума параметра без баффов — от чистой характеристики пешки</summary>
        /// <param name="pawn">Пешка</param>
        /// <param name="maximumKey">Ключ параметра-максимума</param>
        /// <param name="percent">Целые проценты от 0 до <see cref="MaxPercent"/></param>
        internal static long GetPureShare(ExamplePawn pawn, string maximumKey, int percent) =>
            RoundDown(checked(Math.Max(0, pawn.GetParameter(maximumKey).PureInFrame()) * percent), 100);

        /// <summary>
        /// Лечение героя от одного удара: доля снятого с каждой цели, вниз до целого по каждой. Сумма по случайному виду
        /// умножается на его долю и округляется один раз
        /// </summary>
        /// <param name="hero">Герой: действуют его модификаторы получаемого лечения</param>
        /// <param name="composition">Состав способности</param>
        /// <param name="step">Данные шага удара</param>
        /// <param name="dealt">Снятое ударом здоровье, по строке на цель</param>
        /// <param name="percent">Доля снятого, целые проценты</param>
        /// <exception cref="ArgumentOutOfRangeException">Доля меньше 0</exception>
        /// <exception cref="InvalidOperationException">Цель не принадлежит ни одному удару способности</exception>
        internal static long GetVampirism(ExamplePawn hero, AbilityComposition composition, StepData step,
            IReadOnlyList<HealthDealt> dealt, int percent)
        {
            long total = 0;
            var shared = new Dictionary<RandomShare, long>();
            foreach (var row in dealt)
            {
                var healing = CombatMathBus.GetHealing(hero, row.Dealt, percent);
                var share = HitController.FindRandomShare(composition, step, row.Target);
                if (share == null)
                    total += healing;
                else
                    shared[share] = shared.TryGetValue(share, out var sum) ? sum + healing : healing;
            }

            foreach (var pair in shared)
                total += RoundDown(checked(pair.Value * pair.Key.Picked), pair.Key.Total);
            return total;
        }

        /// <summary>
        /// Мана героя за убийства применения: доля максимума маны один раз, сколько бы целей ни погибло от ударов
        /// </summary>
        /// <remarks>
        /// В пробе погибшие случайные цели складывают свои доли, но не больше целого. Это оценка сверху: из 4 целей бой
        /// возьмёт 2, две из четырёх погибнут — здесь вся мана, а точный шанс 5/6
        /// </remarks>
        /// <param name="hero">Герой</param>
        /// <param name="composition">Состав способности</param>
        /// <param name="step">Данные шага поддержки со сводкой всех ударов</param>
        /// <param name="percent">Доля максимума маны, целые проценты</param>
        /// <returns>0 — от ударов никто не погиб</returns>
        /// <exception cref="InvalidOperationException">Цель не принадлежит ни одному удару способности</exception>
        internal static long GetManaOnKill(ExamplePawn hero, AbilityComposition composition, StepData step, int percent)
        {
            var mana = GetShare(hero, ExampleParameterKeys.ManaMax, percent);
            var killed = new List<ExamplePawn>();
            var shared = new Dictionary<RandomShare, int>();
            foreach (var row in step.Summary)
            {
                if (!row.IsLethal || TargetsController.Contains(killed, row.Target))
                    continue;
                killed.Add(row.Target);
                var share = HitController.FindRandomShare(composition, step, row.Target);
                if (share == null)
                    return mana;
                shared[share] = shared.TryGetValue(share, out var count) ? count + 1 : 1;
            }

            long numerator = 0;
            long denominator = 1;
            foreach (var pair in shared)
            {
                numerator = checked(numerator * pair.Key.Total + pair.Value * pair.Key.Picked * denominator);
                denominator = checked(denominator * pair.Key.Total);
            }

            return numerator >= denominator ? mana : RoundDown(checked(mana * numerator), denominator);
        }

        /// <summary>Разделить величину ×100 и отбросить дробную часть единицы</summary>
        private static long RoundDown(long amount, long divisor) =>
            amount / checked(divisor * FixedPoint.Scale) * FixedPoint.Scale;
    }
}
