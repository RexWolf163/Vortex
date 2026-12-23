using System;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.Vocabulary;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Model
{
    /// <summary>
    /// Доля случайного вида цели в пробе: сколько целей выберет бой и из скольких. Проба бьёт всех возможных, поэтому её
    /// числа по каждой цели полные. Содержимое метки <see cref="ExampleJournalTags.AbilityRandomShare"/>.
    /// </summary>
    public sealed class RandomShare
    {
        /// <summary>Доля вида</summary>
        /// <param name="kind">Точный тип вида цели</param>
        /// <param name="picked">Сколько целей выбирается</param>
        /// <param name="total">Из скольких возможных</param>
        /// <exception cref="ArgumentNullException">Нет вида</exception>
        /// <exception cref="ArgumentException">Тип — не конкретный вид цели</exception>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Выбирается меньше одной цели или не меньше, чем есть: выбираются все — доли нет
        /// </exception>
        internal RandomShare(Type kind, int picked, int total)
        {
            if (kind == null)
                throw new ArgumentNullException(nameof(kind));
            if (!TargetKind.IsConcreteKind(kind))
                throw new ArgumentException($"Доля случайных целей: {kind.Name} — не конкретный вид цели.",
                    nameof(kind));
            if (picked < 1 || picked >= total)
                throw new ArgumentOutOfRangeException(nameof(picked), picked,
                    $"Доля вида {kind.Name}: выбирается {picked} из {total}, а нужно от 1 до {total - 1}.");
            Kind = kind;
            Picked = picked;
            Total = total;
        }

        /// <summary>Точный тип вида цели</summary>
        public Type Kind { get; }

        /// <summary>Сколько целей выбирается, не меньше 1</summary>
        public int Picked { get; }

        /// <summary>Из скольких возможных; всегда больше, чем выбирается</summary>
        public int Total { get; }
    }
}
