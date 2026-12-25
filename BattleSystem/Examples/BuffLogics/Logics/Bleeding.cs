using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.AbilityLogics.Controllers;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.BuffLogics.Abstractions;
using Vortex.BattleSystem.Examples.BuffLogics.Controllers;
using Vortex.BattleSystem.Examples.BuffLogics.Model;
using Vortex.BattleSystem.Examples.CombatMath.Bus;
using Vortex.BattleSystem.Examples.CombatMath.Model;
using Vortex.BattleSystem.Examples.Pawn.Controllers;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Controllers;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.Traits.Abstractions;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.BuffLogics.Logics
{
    /// <summary>
    /// Кровотечение: при наложении запоминает урон от обычной атаки источника, а в кадре «периодический урон» снимает его
    /// у носителя. Когда бить, решает <see cref="BleedingReaction"/> того же баффа.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Запомненный урон — доля обычной атаки источника, равная силе из способности в процентах, без крита и без
    /// защиты цели. Он хранится силой баффа, поэтому вместе с <see cref="AbilityStrength"/> кровотечение не
    /// ставится.</item>
    /// <item>Защита носителя учитывается в момент удара. Крита и уклонения у удара нет.</item>
    /// <item>После наложения источник не нужен: он может погибнуть.</item>
    /// <item>Имя поля заморожено: на нём держатся данные пресетов.</item>
    /// </list>
    /// </remarks>
    [Serializable, Preserve]
    public sealed partial class Bleeding : SlotLogic, IFieldKeyUser, IBuffStrengthUser, IBuffValueSource,
        ITriggeredLogic
    {
        private static readonly string[] FieldKeys =
        {
            BuffFieldKeys.Remaining, BuffFieldKeys.Strength, BuffFieldKeys.DamageType
        };

        [SerializeField, Tooltip("Тип урона кровотечения; «Не определён» — тип обычной атаки источника.")]
        private DamageType damageType = new();

        /// <summary>Источник — любой: у наложения это способность другой пешки, у удара — сам носитель</summary>
        public override Type SourceType => null;

        /// <summary>Цель — пешка образца: носитель баффа</summary>
        public override Type TargetType => typeof(ExamplePawn);

        /// <summary>Описание с текущей настройкой</summary>
        public override string Description =>
            "Кровотечение: доля обычной атаки источника, " +
            $"{(damageType.IsDefined ? "урон выбранного типа" : "тип урона — как у атаки источника")}.";

        /// <summary>Поля остатка, силы и типа урона</summary>
        public IReadOnlyCollection<string> RequiredFieldKeys => FieldKeys;

        /// <summary>Срабатывание — каждый удар, даже если защита погасила его целиком</summary>
        bool ITriggeredLogic.HasTriggers => true;

        /// <summary>Периодический урон</summary>
        BuffEffect IBuffValueSource.Effect => BuffEffect.PeriodicDamage;

        /// <summary>Число есть всегда</summary>
        bool IBuffValueSource.HasValue => true;

        /// <summary>Урон одного срабатывания, если бафф наложит этот источник</summary>
        long IBuffValueSource.GetValue(ExamplePawn source, int strength) => GetDamage(source, strength, out _);

        /// <summary>Запомнить урон при наложении или снять его в кадре «периодический урон»</summary>
        /// <param name="context">Вход капсулы; исполнитель кадра — бафф, цель — его носитель</param>
        /// <exception cref="InvalidOperationException">
        /// Данных баффа нет, сила не больше 0, источник — не пешка образца, у него нет обычной атаки, или основа отклонила
        /// запись
        /// </exception>
        /// <exception cref="NotSupportedException">Вид обращения кровотечению не подходит</exception>
        protected override void ExecuteCapsule(in CapsuleContext context)
        {
            var buff = (TraitInstance)context.Metadata.Executor;
            var owner = (ExamplePawn)context.Target;
            switch (context.Metadata.CallKind)
            {
                case CallKinds.Apply:
                    if (!owner.IsDead())
                        Remember(buff, in context);
                    break;
                case ExampleCallKinds.PeriodicDamage:
                    if (!owner.IsDead() && !BuffStateController.IsExtinguished(buff))
                        Strike(buff, owner, in context);
                    break;
                default:
                    throw new NotSupportedException(
                        $"{buff}: кровотечение не отвечает на вид обращения «{context.Metadata.CallKind}».");
            }
        }

        private void Remember(TraitInstance buff, in CapsuleContext context)
        {
            var data = PlacementDataReader.GetBuffData(context.Metadata, buff);
            if (data.Source is not ExamplePawn source)
                throw new InvalidOperationException(
                    $"{buff}: источник кровотечения {data.Source} — не пешка боя, обычной атаки у него нет.");

            BuffStateController.SetStrength(buff, GetDamage(source, data.Strength, out var type), in context);
            BuffStateController.SetDamageTypeNumber(buff, CombatMathBus.GetDamageTypeNumber(type), in context);
        }

        /// <summary>Урон одного срабатывания ×100: доля обычной атаки источника, без крита и без защиты цели</summary>
        /// <param name="source">Пешка-источник</param>
        /// <param name="sharePercent">Доля обычной атаки, целые проценты</param>
        /// <param name="type">Тип урона: из настройки, а не выбран — тип обычной атаки</param>
        private long GetDamage(ExamplePawn source, int sharePercent, out DamageType type)
        {
            var measure = PawnBasicAttack.GetMeasure(source);
            type = damageType.IsDefined ? damageType : measure.DamageType;
            return CombatMathBus.GetDamage(attacker: source, powerKey: measure.PowerKey,
                multiplierPercent: measure.MultiplierPercent, sharePercent: sharePercent, isCritical: false,
                type: type);
        }

        private static void Strike(TraitInstance buff, ExamplePawn owner, in CapsuleContext context)
        {
            var damage = CombatMathBus.GetResistedDamage(owner, buff.GetValue(BuffFieldKeys.Strength),
                CombatMathBus.GetDamageType(BuffStateController.GetDamageTypeNumber(buff)));
            var health = owner.GetParameter(ExampleParameterKeys.Hp);
            health.WriteValueTarget(health.ValueInFrame() - damage, in context);
        }
    }
}
