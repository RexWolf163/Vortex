using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.Pawn.Controllers;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Controllers;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.ImpactRules.Model;

namespace Vortex.BattleSystem.Examples.BuffLogics.Logics
{
    /// <summary>
    /// Реакция Наблюдателя «носитель погиб»: если в кадре у пешки 0 здоровья и есть действующие баффы, ставит один
    /// дочерний кадр «остаток баффа» на всех таких пешек. Гасит баффы <see cref="OwnerDeathLogic"/>. Служебная логика
    /// пакета: в слот-списки не входит, один общий экземпляр.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Смотрит на состояние, а не на то, менялось ли здоровье в этом кадре: бафф, чьё наложение завершилось уже
    /// после гибели, погасит следующий кадр.</item>
    /// <item>О просьбе не помнит: соседние кадры того же корня могут попросить гашение ещё раз. Второе гашение ничего не
    /// делает.</item>
    /// <item>Подготовку и рождение пешек пропускает: до их конца 0 здоровья — не гибель.</item>
    /// </list>
    /// </remarks>
    internal sealed class OwnerDeathReaction : SlotLogic
    {
        /// <summary>Общий экземпляр</summary>
        internal static readonly OwnerDeathReaction Instance = new();

        private OwnerDeathReaction()
        {
        }

        /// <inheritdoc />
        public override Type SourceType => null;

        /// <inheritdoc />
        public override Type TargetType => null;

        /// <inheritdoc />
        public override string Description => "Пешка погибла — погасить её баффы (служебная логика баффов).";

        /// <summary>Поставить кадр гашения на всех погибших с действующими баффами; таких нет — ничего</summary>
        /// <param name="context">Вход реакции; хозяин — носитель службы баффов</param>
        /// <exception cref="InvalidOperationException">Основа отклонила дочерний кадр</exception>
        protected override void ExecuteReaction(in ReactionContext context)
        {
            if (context.Metadata.CallKind == CallKinds.Init ||
                ExampleRosterPhases.Birth.Equals(context.Metadata.Phase))
                return;

            List<BasePawn> dead = null;
            foreach (var target in context.Targets)
                if (target is ExamplePawn pawn && pawn.IsDead() && OwnerDeathLogic.HasActiveBuffs(pawn))
                    (dead ??= new List<BasePawn>()).Add(pawn);
            if (dead == null)
                return;

            if (!ChildFrameController.RequestChildFrame(in context, context.Owner, ExampleCallKinds.BuffRemaining, dead,
                    null))
                throw new InvalidOperationException("Служба баффов: основа отклонила кадр гашения баффов погибших.");
        }
    }
}
