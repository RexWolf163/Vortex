using System;
using UnityEngine;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.CombatMath.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Logics
{
    /// <summary>Вклад «шанс крита»: прибавка к шансу крита всех ударов способности.</summary>
    /// <remarks>Имя поля заморожено: на нём держатся данные пресетов.</remarks>
    [Serializable, Preserve]
    public sealed class CritChanceBonus : HitContributionLogic
    {
        [SerializeField, Tooltip("Прибавка к шансу крита, процентные пункты; минус — крит реже.")]
        private int bonusPoints;

        /// <summary>Описание вклада с текущей прибавкой</summary>
        public override string Description => $"Шанс крита: {bonusPoints:+0;-0;0} п. п.";

        /// <summary>Метка шанса крита</summary>
        protected internal override string Tag => ExampleJournalTags.HitCritShift;

        /// <summary>Прибавка — всегда</summary>
        protected internal override int GetValue(ExamplePawn attacker, ExamplePawn target, DamageType damageType) =>
            bonusPoints;
    }
}
