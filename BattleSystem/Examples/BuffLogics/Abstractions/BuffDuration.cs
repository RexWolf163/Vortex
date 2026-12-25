using System;
using System.Collections.Generic;
using UnityEngine;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.BuffLogics.Controllers;
using Vortex.BattleSystem.Examples.BuffLogics.Logics;
using Vortex.BattleSystem.Examples.BuffLogics.Model;
using Vortex.BattleSystem.Examples.Pawn.Controllers;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.Traits.Abstractions;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.BuffLogics.Abstractions
{
    /// <summary>
    /// Срок баффа: при наложении записывает остаток, а в кадре «остаток баффа» уменьшает его на 1 или гасит бафф. Чем срок
    /// меряется, называет наследник. Когда уменьшать, решает реакция того же баффа, когда заменить —
    /// <see cref="BuffRepeat"/>.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>По этой логике черта и считается баффом: она отвечает на кадр «остаток баффа».</item>
    /// <item>Срок в ходах или получениях урона у баффа один. К нему или вместо него ставится срок в срабатываниях
    /// (<see cref="TriggersDuration"/>); сроков два — бафф гаснет, когда кончится первый.</item>
    /// <item>К концу наложения носитель погиб — наложение отклоняется, остаток не пишется.</item>
    /// <item>Имя поля заморожено: на нём держатся данные пресетов. Наследники — только в этом пакете.</item>
    /// </list>
    /// </remarks>
    [Serializable]
    public abstract partial class BuffDuration : SlotLogic, IFieldKeyUser, IBuffValueSource
    {
        private static readonly string[] FieldKeys = { BuffFieldKeys.Remaining };

        [SerializeField, Min(1), Tooltip("На сколько ходов, получений урона или срабатываний рассчитан бафф; не " +
                                         "меньше 1.")]
        private int count = 1;

        /// <summary>Только для логик пакета</summary>
        private protected BuffDuration()
        {
        }

        /// <summary>Источник — любой: кадр остатка баффу ставит его же носитель, наложение — кто угодно</summary>
        public sealed override Type SourceType => null;

        /// <summary>Цель — пешка образца: носитель баффа</summary>
        public sealed override Type TargetType => typeof(ExamplePawn);

        /// <summary>Своего эффекта нет: срок относится к эффекту баффа, счётчик срабатываний — логики под ним</summary>
        BuffEffect IBuffValueSource.Effect => BuffEffect.None;

        /// <summary>Число есть всегда</summary>
        bool IBuffValueSource.HasValue => true;

        /// <summary>Срок из настройки</summary>
        long IBuffValueSource.GetValue(ExamplePawn source, int strength) => count * FixedPoint.Scale;

        /// <summary>Поле остатка</summary>
        public virtual IReadOnlyCollection<string> RequiredFieldKeys => FieldKeys;

        /// <summary>
        /// Кадры, по которым единицу срока тратит <see cref="BuffDurationReaction"/>; пусто — срок тратит не она
        /// </summary>
        internal abstract IReadOnlyList<string> FrameKinds { get; }

        /// <summary>Единицу тратит только кадр, который снизил носителю здоровье</summary>
        internal abstract bool NeedsHealthLoss { get; }

        /// <summary>Срок из настройки</summary>
        private protected int Count => count;

        /// <summary>Поле, в котором срок хранит остаток</summary>
        /// <param name="buff">Свой бафф</param>
        private protected virtual string GetFieldKey(TraitInstance buff) => BuffFieldKeys.Remaining;

        /// <summary>Остаток, с которого бафф начинается</summary>
        /// <param name="owner">Носитель</param>
        private protected virtual int GetStartRemaining(ExamplePawn owner) => count;

        /// <summary>Записать остаток при наложении или изменить его в кадре «остаток баффа»</summary>
        /// <param name="context">Вход капсулы; исполнитель кадра — бафф, цель — его носитель</param>
        /// <exception cref="ArgumentOutOfRangeException">Срок в настройке меньше 1</exception>
        /// <exception cref="InvalidOperationException">
        /// Кадр остатка поставлен без данных, или основа отклонила запись или снятие
        /// </exception>
        /// <exception cref="NotSupportedException">Вид обращения сроку не подходит</exception>
        protected sealed override void ExecuteCapsule(in CapsuleContext context)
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

            // До прибавки наследника: иначе срок 0 у ходящей пешки сошёл бы за 1
            if (count < 1)
                throw new ArgumentOutOfRangeException(nameof(count), count, $"{buff}: срок в настройке меньше 1.");

            BuffStateController.SetRemaining(buff, GetFieldKey(buff), GetStartRemaining(owner), in context);
        }

        /// <summary>
        /// Гашение здесь — только замена новичком: отклонённый новичок старый бафф не гасит. Уменьшает только тот срок,
        /// который назван в данных кадра. Погибшему срок не считают: его баффы гасит общая служба со своей причиной
        /// </summary>
        private void Change(TraitInstance buff, in CapsuleContext context)
        {
            var order = PlacementDataReader.Get<BuffRemainingOrder>(context.Metadata, buff);
            if (order.IsExtinguish)
            {
                if (!NewcomerRejectionController.IsRejected(context.Root))
                    BuffStateController.Extinguish(buff, order.RemovalReason, in context);
            }
            else if (ReferenceEquals(order.Duration, this) && !((ExamplePawn)context.Target).IsDead())
            {
                BuffStateController.Decrease(buff, GetFieldKey(buff), in context);
            }
        }
    }
}
