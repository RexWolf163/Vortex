using System;
using Vortex.BattleSystem.Examples.AbilityLogics.Controllers;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Logics;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Logics
{
    /// <summary>
    /// Реакция Наблюдателя «новый ход»: на волну начала хода обнуляет счётчики действий ходящей пешки, в том числе когда
    /// ход она пропустит. Служебная логика пакета, один общий экземпляр.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Приоритет — 0: черта, которая читает счётчики на начале хода, видит числа её прошлого хода.</item>
    /// <item>После загрузки посреди хода волны начала нет, и сохранённые числа остаются.</item>
    /// </list>
    /// </remarks>
    internal sealed class ActionCountReset : SlotLogic
    {
        /// <summary>Общий экземпляр</summary>
        internal static readonly ActionCountReset Instance = new();

        private ActionCountReset()
        {
        }

        /// <inheritdoc />
        public override Type SourceType => null;

        /// <inheritdoc />
        public override Type TargetType => null;

        /// <inheritdoc />
        public override string Description => "Начало хода — счётчики действий в 0 (служебная логика способностей).";

        /// <summary>Обнулить счётчики целей волны начала хода</summary>
        /// <param name="context">Вход реакции</param>
        protected override void ExecuteReaction(in ReactionContext context)
        {
            if (!string.Equals(context.Metadata.CallKind, ExampleCallKinds.TurnStart, StringComparison.Ordinal))
                return;

            // Ходящая — адресат волны; context.Targets — весь состав боя, кадр ставится на всех
            foreach (var target in context.Metadata.ActualTargets)
                ((ExamplePawn)target).GetExtension<TurnActionCounters>().Reset();
        }
    }
}
