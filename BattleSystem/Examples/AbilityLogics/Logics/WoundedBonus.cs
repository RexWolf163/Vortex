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
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Logics
{
    /// <summary>
    /// Вклад «по раненому»: добавка к доле урона. Порог здоровья цели задаёт <see cref="HealthThreshold"/> в слоте прямо
    /// над ней.
    /// </summary>
    /// <remarks>
    /// Порог сверяет удар — каждый раз заново. Имена полей заморожены: на них держатся данные пресетов.
    /// </remarks>
    [Serializable, Preserve]
    public sealed partial class WoundedBonus : HitContributionLogic, ITargetKindUser, IConditionUser,
        IAbilityValueSource
    {
        [SerializeReference, InlineProperty, Tooltip("К удару какого вида относится добавка.")]
        private TargetKind targetKind;

        [SerializeField, Tooltip("Добавка к доле урона, процентные пункты; минус ослабляет.")]
        private int bonusPercent;

        /// <summary>Порог здоровья цели</summary>
        ConditionKinds IConditionUser.AllowedConditions => ConditionKinds.HealthThreshold;

        /// <summary>Порог здоровья цели: без него это была бы добавка к любому удару</summary>
        ConditionKinds IConditionUser.RequiredConditions => ConditionKinds.HealthThreshold;

        /// <summary>Добавка к доле урона</summary>
        void IAbilityValueSource.CollectValues(TraitInstance ability, List<AbilityValue> values) =>
            AbilityValuesController.AddWhole(values, this, bonusPercent);

        /// <summary>Описание вклада с текущей добавкой</summary>
        public override string Description => $"Здоровье цели ниже порога: {bonusPercent:+0;-0;0} % к доле урона.";

        /// <summary>Вид цели удара, к которому относится вклад</summary>
        public TargetKind TargetKind => targetKind;

        /// <summary>Метка силы удара</summary>
        protected internal override string Tag => ExampleJournalTags.HitPower;

        /// <summary>Добавка: порог удар уже сверил</summary>
        protected internal override int GetValue(ExamplePawn attacker, ExamplePawn target, DamageType damageType) =>
            bonusPercent;
    }
}
