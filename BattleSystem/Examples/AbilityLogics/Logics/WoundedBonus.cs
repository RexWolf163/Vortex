using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.AbilityLogics.Controllers;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.CombatMath.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Logics
{
    /// <summary>
    /// Вклад «по раненому»: добавка к доле урона, если здоровье цели строго ниже порога. Порог сверяется перед каждым
    /// ударом.
    /// </summary>
    /// <remarks>Имена полей заморожены: на них держатся данные пресетов.</remarks>
    [Serializable, Preserve]
    public sealed partial class WoundedBonus : HitContributionLogic, ITargetKindUser, IValueRequirement
    {
        [SerializeReference, InlineProperty, Tooltip("К удару какого вида относится добавка.")]
        private TargetKind targetKind;

        [SerializeField, Range(TargetStateController.MinThresholdPercent, TargetStateController.MaxThresholdPercent),
         Tooltip("Порог здоровья цели, целые проценты максимума; действует строго ниже.")]
        private int thresholdPercent = 50;

        [SerializeField, Tooltip("Добавка к доле урона, процентные пункты; минус ослабляет.")]
        private int bonusPercent;

        /// <summary>Порог от 1 до 100; добавка — любая</summary>
        void IValueRequirement.CheckValues(List<ValueProblem> problems) =>
            LogicRequirementController.CheckRange(problems, nameof(thresholdPercent), "Порог здоровья, %",
                thresholdPercent, TargetStateController.MinThresholdPercent, TargetStateController.MaxThresholdPercent);

        /// <summary>Описание вклада с текущими числами</summary>
        public override string Description =>
            $"Здоровье цели ниже {thresholdPercent} %: {bonusPercent:+0;-0;0} % к доле урона.";

        /// <summary>Вид цели удара, к которому относится вклад</summary>
        public TargetKind TargetKind => targetKind;

        /// <summary>Метка силы удара</summary>
        protected internal override string Tag => ExampleJournalTags.HitPower;

        /// <summary>Добавка, если цель ранена; иначе 0</summary>
        protected internal override int GetValue(ExamplePawn attacker, ExamplePawn target, DamageType damageType) =>
            TargetStateController.IsHealthBelow(target, thresholdPercent) ? bonusPercent : 0;
    }
}
