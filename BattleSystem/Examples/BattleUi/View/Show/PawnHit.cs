using Vortex.BattleSystem.Examples.BattleUi.Models;
using Vortex.BattleSystem.ImpactRules.Model;

namespace Vortex.BattleSystem.Examples.BattleUi.View.Show
{
    /// <summary>
    /// Попадание по пешке — одно событие одного кадра расчёта: урон, лечение, уклонение или удар без урона
    /// </summary>
    public readonly struct PawnHit
    {
        /// <summary>Исход</summary>
        public HitOutcome Outcome { get; }

        /// <summary>Величина изменения здоровья без знака, целые единицы; здоровье не изменилось — 0</summary>
        public int Value { get; }

        /// <summary>Удар попал критом</summary>
        public bool IsCritical { get; }

        /// <summary>
        /// Бафф, который нанёс периодический урон, — guid его записи; иначе — <c>null</c>
        /// </summary>
        public string BuffId { get; }

        /// <summary>Изменение здоровья со знаком, ×100</summary>
        internal long Change => Outcome switch
        {
            HitOutcome.Damage => -Value * FixedPoint.Scale,
            HitOutcome.Heal => Value * FixedPoint.Scale,
            _ => 0
        };

        internal PawnHit(HitOutcome outcome, int value, bool isCritical = false, string buffId = null)
        {
            Outcome = outcome;
            Value = value;
            IsCritical = isCritical;
            BuffId = buffId;
        }
    }
}
