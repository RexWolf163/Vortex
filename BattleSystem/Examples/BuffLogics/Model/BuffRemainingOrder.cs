using System;

namespace Vortex.BattleSystem.Examples.BuffLogics.Model
{
    /// <summary>
    /// Данные кадра «остаток баффа», который бафф ставит на себя: уменьшить остаток на 1 или погасить с названной
    /// причиной. Гибель носителя этих данных не несёт — такой кадр ставит общая служба, причина в нём всегда одна.
    /// </summary>
    internal sealed class BuffRemainingOrder
    {
        /// <summary>
        /// Уменьшить остаток на 1. Если он дошёл до 0, причину «истёк» называет тот, кто исполняет кадр
        /// </summary>
        internal static readonly BuffRemainingOrder Decrease = new(null);

        private BuffRemainingOrder(string removalReason) => RemovalReason = removalReason;

        /// <summary>Погасить; иначе — уменьшить на 1</summary>
        internal bool IsExtinguish => RemovalReason != null;

        /// <summary>Причина снятия при гашении; при уменьшении — null, снятию её не передавать</summary>
        internal string RemovalReason { get; }

        /// <summary>Погасить с причиной — при замене новым баффом; если новый отклонён, указание не исполняется</summary>
        /// <param name="removalReason">Ключ причины снятия</param>
        /// <exception cref="ArgumentException">Причина пуста</exception>
        internal static BuffRemainingOrder Extinguish(string removalReason)
        {
            if (string.IsNullOrEmpty(removalReason))
                throw new ArgumentException("Гашение баффа без причины снятия.", nameof(removalReason));
            return new BuffRemainingOrder(removalReason);
        }
    }
}
