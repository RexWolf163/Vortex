using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Examples.BuffLogics.Controllers;
using Vortex.BattleSystem.Examples.BuffLogics.Model;
using Vortex.BattleSystem.Examples.Pawn.Controllers;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.Traits.Abstractions;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.BuffLogics.Logics
{
    /// <summary>
    /// Срок баффа: при наложении записывает остаток, а в кадре «остаток баффа» уменьшает его на 1 или гасит бафф. Когда
    /// уменьшать, решает <see cref="BuffDurationReaction"/> того же баффа, когда заменить — <see cref="BuffRepeat"/>.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>По этой логике черта и считается баффом: она отвечает на кадр «остаток баффа». У баффа она ровно одна.</item>
    /// <item>Срок в ходах у наложенного на ходящую пешку на 1 больше: конец текущего хода его ещё не тратит. Наложение,
    /// поставленное волной начала хода, исполняется после неё, когда пешка уже ходит, и эту единицу тоже
    /// получает.</item>
    /// <item>К концу наложения носитель погиб — наложение отклоняется, остаток не пишется.</item>
    /// <item>Имена полей заморожены: на них держатся данные пресетов.</item>
    /// </list>
    /// </remarks>
    [Serializable, Preserve]
    public sealed partial class BuffDuration : SlotLogic, IFieldKeyUser
    {
        private static readonly string[] FieldKeys = { BuffFieldKeys.Remaining };

        [SerializeField, Tooltip("Чем меряется срок: концы хода носителя или полученные им удары, снявшие здоровье.")]
        private BuffDurationUnit unit;

        [SerializeField, Min(1), Tooltip("На сколько ходов или ударов рассчитан бафф; не меньше 1.")]
        private int count = 1;

        /// <summary>Источник — любой: кадр остатка баффу ставит его же носитель, наложение — кто угодно</summary>
        public override Type SourceType => null;

        /// <summary>Цель — пешка образца: носитель баффа</summary>
        public override Type TargetType => typeof(ExamplePawn);

        /// <summary>Описание срока с текущей настройкой</summary>
        public override string Description => unit switch
        {
            BuffDurationUnit.OwnerTurns => $"Срок: ходов носителя — {count}.",
            BuffDurationUnit.HitsTaken => $"Срок: полученных ударов — {count}.",
            _ => throw UnknownUnit()
        };

        /// <summary>Поле остатка</summary>
        public IReadOnlyCollection<string> RequiredFieldKeys => FieldKeys;

        /// <summary>Чем меряется срок</summary>
        internal BuffDurationUnit Unit => unit;

        /// <summary>Записать остаток при наложении или изменить его в кадре «остаток баффа»</summary>
        /// <param name="context">Вход капсулы; исполнитель кадра — бафф, цель — его носитель</param>
        /// <exception cref="ArgumentOutOfRangeException">Срок в настройке меньше 1, или единица срока неизвестна</exception>
        /// <exception cref="InvalidOperationException">
        /// Кадр остатка поставлен без данных, или основа отклонила запись или снятие
        /// </exception>
        /// <exception cref="NotSupportedException">Вид обращения сроку не подходит</exception>
        protected override void ExecuteCapsule(in CapsuleContext context)
        {
            var buff = (TraitInstance)context.Metadata.Executor;
            switch (context.Metadata.CallKind)
            {
                case CallKinds.Apply:
                    Begin(buff, (ExamplePawn)context.Target, in context);
                    break;
                case ExampleCallKinds.BuffRemaining:
                    Change(buff, in context);
                    break;
                default:
                    throw new NotSupportedException(
                        $"{buff}: срок не отвечает на вид обращения «{context.Metadata.CallKind}».");
            }
        }

        private void Begin(TraitInstance buff, ExamplePawn owner, in CapsuleContext context)
        {
            if (owner.IsDead())
            {
                NewcomerRejectionController.Reject(context.Metadata, buff, "носитель погиб");
                return;
            }

            // До прибавки за текущий ход: иначе срок 0 у ходящей пешки сошёл бы за 1
            if (count < 1)
                throw new ArgumentOutOfRangeException(nameof(count), count, $"{buff}: срок в настройке меньше 1.");

            var isOwnTurn = unit switch
            {
                BuffDurationUnit.OwnerTurns => ReferenceEquals(BattleBus.CurrentTurn.Pawn, owner),
                BuffDurationUnit.HitsTaken => false,
                _ => throw UnknownUnit()
            };
            BuffStateController.SetRemaining(buff, isOwnTurn ? count + 1 : count, in context);
        }

        /// <summary>Гашение здесь — только замена новичком: отклонённый новичок старый бафф не гасит</summary>
        private static void Change(TraitInstance buff, in CapsuleContext context)
        {
            var order = PlacementDataReader.Get<BuffRemainingOrder>(context.Metadata, buff);
            if (!order.IsExtinguish)
                BuffStateController.Decrease(buff, in context);
            else if (!NewcomerRejectionController.IsRejected(context.Root))
                BuffStateController.Extinguish(buff, order.RemovalReason, in context);
        }

        private ArgumentOutOfRangeException UnknownUnit() =>
            new(nameof(unit), unit, "Неизвестная единица срока баффа.");
    }
}
