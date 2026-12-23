using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.ImpactRules.Controllers;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.ImpactRules.Model.Enums;

namespace Vortex.BattleSystem.Examples.CombatMath.Controllers
{
    /// <summary>
    /// Сбор модификаторов пешки по ключу и их суммы по видам — общий для всех расчётов. Здесь же проценты и процентные
    /// пункты переводятся из величины модификатора (×100) в целые. Что значит ключ, какие виды у него допустимы и пункты
    /// ли его прибавки, решает вызывающий.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Дробный процент — исключение, и проверяется каждый модификатор, а не сумма: два по 0,5 % дали бы целую
    /// сумму и скрыли бы ошибку данных.</item>
    /// <item>Расчёт, вызванный источником модификаторов во время сбора, получает исключение: вложенный сбор отвергает
    /// основа, и внешний сбор она отвергает тоже.</item>
    /// </list>
    /// </remarks>
    internal static class ModifierSumController
    {
        /// <summary>
        /// Буфер одного сбора; вне вызова пуст. Основа дописывает в него уже после опроса источников, поэтому вложенный
        /// вызов его не портит
        /// </summary>
        private static readonly List<Modifier> Buffer = new();

        /// <summary>Суммы по ключу параметра: прибавок в единицах параметра (×100) и целых процентов</summary>
        /// <param name="pawn">Пешка</param>
        /// <param name="key">Ключ модификаторов</param>
        /// <param name="operation">Имя операции — для текста отказа</param>
        internal static (long Additions, int Percents) Sum(ExamplePawn pawn, string key, string operation)
        {
            var (additions, percents) = Collect(pawn, key, null, false, operation);
            return (additions, ToWhole(percents, pawn, key, operation));
        }

        /// <summary>Сумма целых процентных пунктов по ключу, у которого допустимы только прибавки</summary>
        /// <inheritdoc cref="Sum"/>
        internal static int SumPoints(ExamplePawn pawn, string key, string operation) =>
            ToWhole(Collect(pawn, key, ModifierType.Additive, true, operation).Additions, pawn, key, operation);

        /// <summary>Сумма целых процентов по ключу, у которого допустимы только проценты</summary>
        /// <inheritdoc cref="Sum"/>
        internal static int SumPercents(ExamplePawn pawn, string key, string operation) =>
            ToWhole(Collect(pawn, key, ModifierType.Multiplicative, false, operation).Percents, pawn, key, operation);

        /// <summary>
        /// Сбор и суммы ×100; <c>only</c> — единственный допустимый вид модификатора, <c>null</c> — допустимы оба;
        /// <c>additionsArePoints</c> — прибавки ключа — процентные пункты и должны быть целыми
        /// </summary>
        private static (long Additions, long Percents) Collect(ExamplePawn pawn, string key, ModifierType? only,
            bool additionsArePoints, string operation)
        {
            Buffer.Clear();
            try
            {
                bool collected;
                try
                {
                    collected = pawn.CollectModifiers(key, Buffer);
                }
                catch (Exception exception)
                {
                    throw new InvalidOperationException(
                        $"{operation}: пешка {pawn.Id}, источник модификаторов «{key}» отказал: {exception.Message}",
                        exception);
                }

                if (!collected)
                    throw new InvalidOperationException(
                        $"{operation}: пешка {pawn.Id}, сбор модификаторов «{key}» отказал — причина в логе.");

                long additions = 0;
                long percents = 0;
                foreach (var modifier in Buffer)
                {
                    if (only.HasValue && modifier.Type != only.Value)
                        throw new InvalidOperationException(
                            $"{operation}: пешка {pawn.Id}, модификатор «{key}» вида {modifier.Type} — " +
                            $"у этого ключа допустим только вид {only.Value}.");

                    switch (modifier.Type)
                    {
                        case ModifierType.Additive:
                            if (additionsArePoints)
                                RequireWhole(modifier, pawn, key, operation);
                            additions = Add(additions, modifier.Value, pawn, key, operation);
                            break;
                        case ModifierType.Multiplicative:
                            RequireWhole(modifier, pawn, key, operation);
                            percents = Add(percents, modifier.Value, pawn, key, operation);
                            break;
                        default:
                            throw new InvalidOperationException(
                                $"{operation}: пешка {pawn.Id}, модификатор «{key}» неизвестного вида {modifier.Type}.");
                    }
                }

                return (additions, percents);
            }
            finally
            {
                Buffer.Clear();
            }
        }

        /// <summary>Процент или процентный пункт модификатора — целый: величина кратна 100</summary>
        private static void RequireWhole(in Modifier modifier, ExamplePawn pawn, string key, string operation)
        {
            if (modifier.Value % FixedPoint.Scale != 0)
                throw new InvalidOperationException(
                    $"{operation}: пешка {pawn.Id}, модификатор «{key}» от {modifier.Author.GetType().Name} — дробный " +
                    $"процент: величина {modifier.Value} не кратна {FixedPoint.Scale} (20 % = 2000).");
        }

        private static long Add(long sum, long value, ExamplePawn pawn, string key, string operation)
        {
            try
            {
                return checked(sum + value);
            }
            catch (OverflowException exception)
            {
                throw OutOfRange(pawn, key, operation, exception);
            }
        }

        /// <summary>Сумма ×100 из целых процентов — в целые проценты</summary>
        private static int ToWhole(long sum, ExamplePawn pawn, string key, string operation)
        {
            try
            {
                return checked((int)(sum / FixedPoint.Scale));
            }
            catch (OverflowException exception)
            {
                throw OutOfRange(pawn, key, operation, exception);
            }
        }

        private static OverflowException OutOfRange(ExamplePawn pawn, string key, string operation,
            OverflowException exception) =>
            new($"{operation}: пешка {pawn.Id}, сумма модификаторов «{key}» вышла за предел числа.", exception);
    }
}
