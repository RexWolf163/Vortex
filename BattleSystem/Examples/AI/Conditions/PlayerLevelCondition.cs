using System;
using UnityEngine;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.AI.Abstractions;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Examples.Pawn.Model;

namespace Vortex.BattleSystem.Examples.AI.Conditions
{
    /// <summary>Уровень пешек игрока в этом бою — в заданных границах, включая сами границы.</summary>
    /// <remarks>
    /// Считаются все пешки стороны игрока, кроме изгнанных: павшие — тоже. Имена полей заморожены данными ассетов.
    /// </remarks>
    [Serializable, Preserve]
    public sealed partial class PlayerLevelCondition : BattleCondition
    {
        private const int PlayerSide = 0;

        [SerializeField, Tooltip("Какой уровень сравнивать: средний по пешкам игрока или наибольший.")]
        private LevelMeasure measure = LevelMeasure.Average;

        [SerializeField, Min(1), Tooltip("Наименьший уровень, при котором условие выполнено; не меньше 1.")]
        private int from = 1;

        [SerializeField, Min(1), Tooltip("Наибольший уровень, при котором условие выполнено; не меньше «от».")]
        private int to = 1;

        /// <summary>Подпись с границами</summary>
        protected override string GetLabel() =>
            $"{(measure == LevelMeasure.Average ? "Средний" : "Наибольший")} уровень пешек игрока: от {from} до {to}";

        /// <summary>Средний уровень сравнивается без округления</summary>
        /// <exception cref="InvalidOperationException">У игрока нет ни одной неизгнанной пешки</exception>
        protected override bool Check(ExamplePawn pawn)
        {
            long sum = 0;
            var count = 0;
            var highest = 0;
            foreach (var entry in BattleBus.Data.Index.GetSide(PlayerSide))
            {
                if (entry.IsExiled)
                    continue;
                sum += entry.Pawn.Level;
                count++;
                highest = Math.Max(highest, entry.Pawn.Level);
            }

            if (count == 0)
                throw new InvalidOperationException("Условие по уровню: у игрока нет ни одной неизгнанной пешки.");
            return measure == LevelMeasure.Highest
                ? highest >= from && highest <= to
                : sum >= (long)from * count && sum <= (long)to * count;
        }
    }
}
