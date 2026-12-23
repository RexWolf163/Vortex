using System;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Model
{
    /// <summary>
    /// След вклада логики в удар по одной цели. Содержимое меток <see cref="ExampleJournalTags.HitPower"/> (величина —
    /// проценты) и <see cref="ExampleJournalTags.HitCritShift"/> (величина — процентные пункты).
    /// </summary>
    /// <remarks>Пишет его только сам удар, когда складывает вклады; расчёт след не читает.</remarks>
    public sealed class HitContribution
    {
        /// <summary>Вклад в удар</summary>
        /// <param name="kind">Точный тип вида цели удара</param>
        /// <param name="target">Цель</param>
        /// <param name="value">Величина, целое; минус ослабляет</param>
        internal HitContribution(Type kind, ExamplePawn target, int value)
        {
            Kind = kind;
            Target = target;
            Value = value;
        }

        /// <summary>Точный тип вида цели удара</summary>
        public Type Kind { get; }

        /// <summary>Цель</summary>
        public ExamplePawn Target { get; }

        /// <summary>Величина, целое: проценты у силы удара, процентные пункты у шанса крита</summary>
        public int Value { get; }
    }
}
