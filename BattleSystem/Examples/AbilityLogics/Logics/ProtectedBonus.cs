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
    /// Вклад «по защищённому»: добавка к доле урона, если у цели щит или положительное сопротивление — урону любого типа
    /// либо типу этого удара.
    /// </summary>
    /// <remarks>Имена полей заморожены: на них держатся данные пресетов.</remarks>
    [Serializable, Preserve]
    public sealed partial class ProtectedBonus : HitContributionLogic, ITargetKindUser, IAbilityValueSource
    {
        [SerializeReference, InlineProperty, Tooltip("К удару какого вида относится добавка.")]
        private TargetKind targetKind;

        [SerializeField, Tooltip("Добавка к доле урона, процентные пункты; минус ослабляет.")]
        private int bonusPercent;

        /// <summary>Добавка к доле урона</summary>
        void IAbilityValueSource.CollectValues(TraitInstance ability, List<AbilityValue> values) =>
            AbilityValuesController.AddWhole(values, this,bonusPercent);

        /// <summary>Описание вклада с текущей добавкой</summary>
        public override string Description =>
            $"Цель со щитом или сопротивлением: {bonusPercent:+0;-0;0} % к доле урона.";

        /// <summary>Вид цели удара, к которому относится вклад</summary>
        public TargetKind TargetKind => targetKind;

        /// <summary>Метка силы удара</summary>
        protected internal override string Tag => ExampleJournalTags.HitPower;

        /// <summary>Добавка, если цель защищена; иначе 0</summary>
        protected internal override int GetValue(ExamplePawn attacker, ExamplePawn target, DamageType damageType) =>
            TargetStateController.IsProtected(target, damageType) ? bonusPercent : 0;
    }
}
