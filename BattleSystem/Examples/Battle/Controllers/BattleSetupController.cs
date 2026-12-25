using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.Battle.Abstractions;
using Vortex.BattleSystem.Examples.Battle.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;

namespace Vortex.BattleSystem.Examples.Battle.Controllers
{
    /// <summary>
    /// Правила старта из состава: допустимость состава (не пуст, участники заданы, на стороне не больше максимума) и
    /// данные рождения по долям настроек — стартовые HP и мана с округлением вниз, отсчёт хода 0. Пешек не создаёт.
    /// </summary>
    internal static class BattleSetupController
    {
        /// <summary>
        /// Состав допустим: состав и обе стороны заданы, участники не пусты, на стороне не больше максимума
        /// </summary>
        /// <param name="setup">Состав боя</param>
        /// <param name="maxPawnsPerSide">Максимум пешек на стороне</param>
        /// <returns>Допустим; нет — ошибка в лог</returns>
        internal static bool Check(BattleSetup setup, int maxPawnsPerSide)
        {
            if (setup == null)
                return Refuse("состав не задан");
            return CheckSide(setup.Side0, 0, maxPawnsPerSide) && CheckSide(setup.Side1, 1, maxPawnsPerSide);
        }

        /// <summary>
        /// Данные рождения для боя: HP и мана — доля × максимум с округлением вниз, отсчёт хода 0; остальное — как у
        /// участника. Нет значений или максимума — значение не пишется (откажет проверка рождения пешки)
        /// </summary>
        /// <param name="source">Данные рождения от участника</param>
        /// <param name="hpShare">Стартовая доля HP</param>
        /// <param name="manaShare">Стартовая доля маны</param>
        internal static PawnBirthData CreateBirthData(PawnBirthData source, float hpShare, float manaShare)
        {
            var sourceValues = source.Core.Values;
            if (sourceValues == null)
                return source;

            var values = new Dictionary<string, long>(sourceValues.Count, StringComparer.Ordinal);
            foreach (var pair in sourceValues)
                values.Add(pair.Key, pair.Value);
            WriteShare(values, ExampleParameterKeys.Hp, ExampleParameterKeys.HpMax, hpShare);
            WriteShare(values, ExampleParameterKeys.Mana, ExampleParameterKeys.ManaMax, manaShare);
            values[ExampleParameterKeys.Countdown] = 0;
            return new PawnBirthData(source.Core.Id, source.Core.ClassKey, source.Core.Level, values, source.Traits);
        }

        private static void WriteShare(Dictionary<string, long> values, string key, string maxKey, float share)
        {
            if (values.TryGetValue(maxKey, out var max))
                values[key] = (long)Math.Floor((decimal)share * max);
        }

        private static bool CheckSide(IReadOnlyList<IBattleParticipant> side, int number, int maxPawnsPerSide)
        {
            if (side == null)
                return Refuse($"сторона {number} не задана");
            if (side.Count > maxPawnsPerSide)
                return Refuse($"на стороне {number} участников {side.Count}, а максимум {maxPawnsPerSide}");
            for (var i = 0; i < side.Count; i++)
                if (side[i] == null)
                    return Refuse($"участник {i} стороны {number} не задан");
            return true;
        }

        private static bool Refuse(string problem)
        {
            BattleTools.Error($"Старт боя из состава отклонён: {problem}.");
            return false;
        }
    }
}
