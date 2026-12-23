using System;
using Vortex.BattleSystem.Examples.Pawn.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Model
{
    /// <summary>Итог одного удара применения по одной цели. Урон добивания сюда не входит</summary>
    public sealed class HitSummaryRow
    {
        /// <summary>Строка сводки</summary>
        /// <param name="hitNumber">Номер удара, с 1</param>
        /// <param name="target">Цель удара</param>
        /// <param name="isLanded">Удар попал</param>
        /// <param name="isCritical">Удар попал критом</param>
        /// <param name="dealt">Снятое здоровье ×100</param>
        /// <param name="isLethal">Удар убил цель</param>
        /// <exception cref="ArgumentNullException">Нет цели</exception>
        /// <exception cref="ArgumentOutOfRangeException">Номер меньше 1 или снятое меньше 0</exception>
        /// <exception cref="ArgumentException">У промаха есть крит, снятое здоровье или смерть цели</exception>
        internal HitSummaryRow(int hitNumber, ExamplePawn target, bool isLanded, bool isCritical, long dealt,
            bool isLethal)
        {
            if (hitNumber < 1)
                throw new ArgumentOutOfRangeException(nameof(hitNumber), hitNumber, "Сводка: номер удара меньше 1.");
            if (dealt < 0)
                throw new ArgumentOutOfRangeException(nameof(dealt), dealt, "Сводка: снятое здоровье меньше 0.");
            if (!isLanded && (isCritical || dealt != 0 || isLethal))
                throw new ArgumentException("Сводка: у промаха не бывает крита, снятого здоровья и смерти цели.",
                    nameof(isLanded));
            HitNumber = hitNumber;
            Target = target ?? throw new ArgumentNullException(nameof(target));
            IsLanded = isLanded;
            IsCritical = isCritical;
            Dealt = dealt;
            IsLethal = isLethal;
        }

        /// <summary>Номер удара, с 1</summary>
        public int HitNumber { get; }

        /// <summary>Цель удара</summary>
        public ExamplePawn Target { get; }

        /// <summary>Удар попал; иначе цель увернулась</summary>
        public bool IsLanded { get; }

        /// <summary>Удар попал критом</summary>
        public bool IsCritical { get; }

        /// <summary>Снятое ударом здоровье, ×100; не больше здоровья цели до удара</summary>
        public long Dealt { get; }

        /// <summary>Удар убил цель</summary>
        public bool IsLethal { get; }
    }
}
