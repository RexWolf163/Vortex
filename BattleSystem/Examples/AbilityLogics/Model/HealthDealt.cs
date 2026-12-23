using System;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Model
{
    /// <summary>
    /// Здоровье, снятое ударом с одной цели. Содержимое метки <see cref="ExampleJournalTags.HitDealt"/>. Урон добивания
    /// сюда не входит.
    /// </summary>
    public sealed class HealthDealt
    {
        /// <summary>Снятое здоровье</summary>
        /// <param name="target">Цель удара</param>
        /// <param name="dealt">Снято ×100</param>
        /// <param name="isLethal">После удара здоровья у цели не осталось</param>
        /// <exception cref="ArgumentNullException">Нет цели</exception>
        /// <exception cref="ArgumentOutOfRangeException">Снятое меньше 0</exception>
        internal HealthDealt(ExamplePawn target, long dealt, bool isLethal)
        {
            if (dealt < 0)
                throw new ArgumentOutOfRangeException(nameof(dealt), dealt, "Снятое здоровье меньше 0.");
            Target = target ?? throw new ArgumentNullException(nameof(target));
            Dealt = dealt;
            IsLethal = isLethal;
        }

        /// <summary>Цель удара</summary>
        public ExamplePawn Target { get; }

        /// <summary>Снято, ×100: меньшее из здоровья до удара и урона</summary>
        public long Dealt { get; }

        /// <summary>После удара здоровья у цели не осталось</summary>
        public bool IsLethal { get; }
    }
}
