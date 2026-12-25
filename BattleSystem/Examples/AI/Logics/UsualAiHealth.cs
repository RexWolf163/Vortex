using System;
using System.Collections.Generic;
using System.Linq;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.AI.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;

namespace Vortex.BattleSystem.Examples.AI.Logics
{
    /// <summary>
    /// Здоровье глазами обычного ИИ: доли, кого и насколько вылечила проба, какое лечение выгоднее. Читает настоящие
    /// значения пешек, величины — ×100.
    /// </summary>
    internal static class UsualAiHealth
    {
        /// <summary>Доля здоровья от максимума, от 0; у павшей — 0</summary>
        /// <param name="pawn">Пешка</param>
        internal static double GetShare(ExamplePawn pawn) =>
            (double)GetHealth(pawn) / Read(pawn, ExampleParameterKeys.HpMax);

        /// <summary>
        /// Какую долю своего максимума потеряет цель. Удар сверх остатка считается целиком: иначе добивать было бы
        /// невыгодно
        /// </summary>
        /// <param name="trial">Проба удара</param>
        /// <param name="target">Цель</param>
        internal static double GetLostShare(AbilityTrial trial, ExamplePawn target)
        {
            foreach (var row in trial.Pawns)
                if (ReferenceEquals(row.Pawn, target))
                    return -(double)row.HealthChange / Read(target, ExampleParameterKeys.HpMax);
            return 0;
        }

        /// <summary>Кого из своих вылечит или поднимет способность; пусто — это не лечение</summary>
        /// <param name="trial">Проба способности без ударов</param>
        /// <param name="situation">Обстановка</param>
        internal static List<HealedPawn> GetHealed(AbilityTrial trial, AiSituation situation)
        {
            var healed = new List<HealedPawn>();
            foreach (var row in trial.Pawns)
            {
                var before = GetHealth(row.Pawn);
                var after = Read(row.Pawn, ExampleParameterKeys.Hp) + row.HealthChange;
                if (after > before && situation.Allies.Contains(row.Pawn))
                    healed.Add(new HealedPawn(row.Pawn, after - before, IsBelowMax(row.Pawn, after)));
            }

            foreach (var chance in trial.Events)
                if (chance.Indicator == ImpactNumberKeys.ReviveChance && chance.Amount is { } health)
                    healed.Add(new HealedPawn(chance.Target, health * Math.Min(chance.Chance, 100) / 100,
                        IsBelowMax(chance.Target, health)));
            return healed;
        }

        /// <summary>Проба лечит именно эту пешку</summary>
        /// <param name="trial">Проба</param>
        /// <param name="situation">Обстановка</param>
        /// <param name="pawn">Раненая</param>
        internal static bool IsHealed(AbilityTrial trial, AiSituation situation, ExamplePawn pawn) =>
            GetHealed(trial, situation).Any(row => ReferenceEquals(row.Pawn, pawn));

        /// <summary>
        /// Лечение выгоднее другого: больше восстановлено за единицу цены. Бесплатное впереди, среди бесплатных — где
        /// восстановлено больше; равенство — не выгоднее
        /// </summary>
        /// <param name="trial">Проба</param>
        /// <param name="other">С чем сравнивают</param>
        /// <param name="situation">Обстановка</param>
        internal static bool IsBetter(AbilityTrial trial, AbilityTrial other, AiSituation situation)
        {
            var price = UsualAiAbility.GetPrice(trial.Answer);
            var otherPrice = UsualAiAbility.GetPrice(other.Answer);
            var restored = GetHealed(trial, situation).Sum(row => row.Restored);
            var otherRestored = GetHealed(other, situation).Sum(row => row.Restored);
            if (price == 0 || otherPrice == 0)
                return price == otherPrice ? restored > otherRestored : price == 0;
            return checked(restored * otherPrice) > checked(otherRestored * price);
        }

        private static bool IsBelowMax(ExamplePawn pawn, long health) => health < Read(pawn, ExampleParameterKeys.HpMax);

        /// <summary>Здоровье, от 0: удар сверх остатка уводит его ниже</summary>
        private static long GetHealth(ExamplePawn pawn) => Math.Max(0, Read(pawn, ExampleParameterKeys.Hp));

        private static long Read(ExamplePawn pawn, string key) => pawn.GetParameter(key).Value.RealValue;
    }
}
