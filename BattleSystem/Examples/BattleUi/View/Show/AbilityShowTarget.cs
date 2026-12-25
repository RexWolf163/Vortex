using System.Collections.Generic;
using Vortex.BattleSystem.Examples.BattleUi.Models;
using Vortex.BattleSystem.Examples.Pawn.Model;

namespace Vortex.BattleSystem.Examples.BattleUi.View.Show
{
    /// <summary>
    /// Цель показа применения: что применение сделало с одной пешкой. Значения — итог расчёта; пишут сборка показа и
    /// <see cref="BattleShowBus"/>
    /// </summary>
    public sealed class AbilityShowTarget
    {
        /// <summary>Попадания в порядке кадров расчёта</summary>
        internal readonly List<PawnHit> HitList = new();

        /// <summary>Изменения с баффами в порядке расчёта</summary>
        internal readonly List<PawnBuffChange> BuffChangeList = new();

        /// <summary>Пешка-цель</summary>
        public ExamplePawn Pawn { get; }

        /// <summary>Исход применения по цели целиком</summary>
        public HitOutcome Outcome { get; internal set; }

        /// <summary>Изменение здоровья со знаком, ×100: сумма по всем попаданиям</summary>
        public long HealthChange { get; internal set; }

        /// <summary>Попадания в порядке кадров расчёта; хотя бы одно есть всегда</summary>
        public IReadOnlyList<PawnHit> Hits => HitList;

        /// <summary>
        /// Что случилось с баффами цели: по одному изменению на бафф. Применение накладывало его несколько раз — лёг, если
        /// лёг хотя бы раз
        /// </summary>
        public IReadOnlyList<PawnBuffChange> BuffChanges => BuffChangeList;

        /// <summary>По цели били: урон, удар без урона или уклонение. Поддержка и баффы — нет</summary>
        public bool IsStruck => HitList.Exists(hit =>
            hit.Outcome is HitOutcome.Damage or HitOutcome.NoDamage or HitOutcome.Dodge);

        /// <summary>Хотя бы один удар по цели попал критом</summary>
        public bool IsCritical => HitList.Exists(hit => hit.IsCritical);

        /// <summary>Цель показана: реакция сыграна, здоровье на экране учитывает изменение</summary>
        public bool IsShown { get; internal set; }

        internal AbilityShowTarget(ExamplePawn pawn) => Pawn = pawn;
    }
}
