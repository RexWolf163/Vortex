using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.AbilityLogics.Controllers;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Pawn.Controllers;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Controllers;
using Vortex.BattleSystem.ImpactRules.Logics;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Logics
{
    /// <summary>
    /// Восстановление маны за ход: живой владелец получает характеристику маны за вычетом штрафа, вниз до целого.
    /// Штраф — постоянная часть и прибавка за каждую атаку и каждое умение прошлого хода, всего не больше 100 %.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Характеристика маны — без баффов: бафф максимума восстановление не меняет.</item>
    /// <item>Кадр ставит <see cref="ManaRegenReaction"/> той же черты — без неё мана не вернётся.</item>
    /// <item>Выше максимума ману не пускает предел ресурса, не эта логика.</item>
    /// <item>Имена полей заморожены: на них держатся данные пресетов.</item>
    /// </list>
    /// </remarks>
    [Serializable, Preserve]
    public sealed partial class ManaRegen : SlotLogic, IAnsweredKindsRequirement, IValueRequirement
    {
        private const int MaxPenalty = 100;

        [SerializeField, Range(0, MaxPenalty), Tooltip("Штраф, который действует всегда, целые проценты.")]
        private int basePenalty = 25;

        [SerializeField, Range(0, MaxPenalty), Tooltip("Штраф за каждую обычную атаку прошлого хода, целые проценты.")]
        private int attackPenalty = 25;

        [SerializeField, Range(0, MaxPenalty), Tooltip("Штраф за каждое умение прошлого хода, целые проценты.")]
        private int skillPenalty = 30;

        /// <summary>Восстановление маны</summary>
        IReadOnlyList<string> IAnsweredKindsRequirement.RequiredKinds => new[] { ExampleCallKinds.ManaRegen };

        /// <summary>Источник — пешка образца: кадр ставит черта владельца</summary>
        public override Type SourceType => typeof(ExamplePawn);

        /// <summary>Цель — пешка образца: владелец</summary>
        public override Type TargetType => typeof(ExamplePawn);

        /// <summary>Описание с текущими штрафами</summary>
        public override string Description =>
            $"Мана за ход: характеристика маны минус {basePenalty} %, за атаку — ещё {attackPenalty} %, за умение — " +
            $"{skillPenalty} %.";

        /// <summary>Штрафы от 0 до 100</summary>
        void IValueRequirement.CheckValues(List<ValueProblem> problems)
        {
            LogicRequirementController.CheckRange(problems, nameof(basePenalty), "Постоянный штраф, %", basePenalty, 0,
                MaxPenalty);
            LogicRequirementController.CheckRange(problems, nameof(attackPenalty), "Штраф за атаку, %", attackPenalty,
                0, MaxPenalty);
            LogicRequirementController.CheckRange(problems, nameof(skillPenalty), "Штраф за умение, %", skillPenalty, 0,
                MaxPenalty);
        }

        /// <summary>Вернуть ману владельцу; погиб в начале хода — ничего</summary>
        /// <param name="context">Вход капсулы кадра «восстановление маны»; цель — владелец</param>
        /// <exception cref="InvalidOperationException">Кадр поставлен без действий прошлого хода</exception>
        /// <exception cref="NotSupportedException">Вид обращения логике не подходит</exception>
        protected override void ExecuteCapsule(in CapsuleContext context)
        {
            if (!string.Equals(context.Metadata.CallKind, ExampleCallKinds.ManaRegen, StringComparison.Ordinal))
                throw new NotSupportedException(
                    $"{nameof(ManaRegen)} не отвечает на вид обращения «{context.Metadata.CallKind}».");

            var owner = (ExamplePawn)context.Target;
            if (owner.IsDead())
                return;
            var actions = AbilityJournal.GetPlacementData<TurnActions>(context.Metadata);
            var penalty = basePenalty + (long)attackPenalty * actions.Attacks + (long)skillPenalty * actions.Skills;
            var percent = MaxPenalty - (int)Math.Min(MaxPenalty, penalty);
            var mana = owner.GetParameter(ExampleParameterKeys.Mana);
            mana.WriteValueTarget(
                mana.ValueInFrame() + RecoveryController.GetPureShare(owner, ExampleParameterKeys.ManaMax, percent),
                context);
        }
    }
}
