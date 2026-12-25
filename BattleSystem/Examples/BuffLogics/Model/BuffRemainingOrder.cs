using System;
using Vortex.BattleSystem.Examples.BuffLogics.Abstractions;

namespace Vortex.BattleSystem.Examples.BuffLogics.Model
{
    /// <summary>
    /// Данные кадра «остаток баффа», который бафф ставит на себя: уменьшить один из сроков на 1 или погасить бафф с
    /// названной причиной. Гибель носителя этих данных не несёт — такой кадр ставит общая служба, причина в нём всегда
    /// одна.
    /// </summary>
    internal sealed class BuffRemainingOrder
    {
        private BuffRemainingOrder(BuffDuration duration, string removalReason)
        {
            Duration = duration;
            RemovalReason = removalReason;
        }

        /// <summary>Погасить; иначе — уменьшить <see cref="Duration"/> на 1</summary>
        internal bool IsExtinguish => RemovalReason != null;

        /// <summary>Какой срок уменьшить; при гашении — null</summary>
        internal BuffDuration Duration { get; }

        /// <summary>Причина снятия при гашении; при уменьшении — null, снятию её не передавать</summary>
        internal string RemovalReason { get; }

        /// <summary>
        /// Уменьшить срок на 1. Если он дошёл до 0, причину «истёк» называет тот, кто исполняет кадр
        /// </summary>
        /// <param name="duration">Срок того же баффа</param>
        /// <exception cref="ArgumentNullException">Срок не назван</exception>
        internal static BuffRemainingOrder Decrease(BuffDuration duration) =>
            new(duration ?? throw new ArgumentNullException(nameof(duration)), null);

        /// <summary>Погасить с причиной — при замене новым баффом; если новый отклонён, указание не исполняется</summary>
        /// <param name="removalReason">Ключ причины снятия</param>
        /// <exception cref="ArgumentException">Причина пуста</exception>
        internal static BuffRemainingOrder Extinguish(string removalReason)
        {
            if (string.IsNullOrEmpty(removalReason))
                throw new ArgumentException("Гашение баффа без причины снятия.", nameof(removalReason));
            return new BuffRemainingOrder(null, removalReason);
        }
    }
}
