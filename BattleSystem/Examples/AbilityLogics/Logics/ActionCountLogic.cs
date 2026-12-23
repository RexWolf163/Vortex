using System;
using Vortex.BattleSystem.Examples.AbilityLogics.Controllers;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Logics;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Logics
{
    /// <summary>
    /// Реакция Наблюдателя «учёт действий»: на кадр оплаты прибавляет владельцу способности одну атаку, если это его
    /// обычная атака, иначе одно умение. Служебная логика пакета, один общий экземпляр.
    /// </summary>
    /// <remarks>
    /// Приоритет — 0: черта, которая читает счётчики в том же кадре оплаты, видит число без этого применения. У пешки нет
    /// расширения счётчиков — исключение: бой уходит в «Отказ» на первом же применении, а чаще — ещё на начале хода.
    /// </remarks>
    internal sealed class ActionCountLogic : SlotLogic
    {
        /// <summary>Общий экземпляр</summary>
        internal static readonly ActionCountLogic Instance = new();

        private ActionCountLogic()
        {
        }

        /// <inheritdoc />
        public override Type SourceType => null;

        /// <inheritdoc />
        public override Type TargetType => null;

        /// <inheritdoc />
        public override string Description => "Оплата — плюс одна атака или умение за ход (служебная логика способностей).";

        /// <summary>Учесть применение на кадре оплаты</summary>
        /// <param name="context">Вход реакции</param>
        protected override void ExecuteReaction(in ReactionContext context)
        {
            if (!string.Equals(context.Metadata.CallKind, ExampleCallKinds.AbilityPayment, StringComparison.Ordinal))
                return;

            var ability = AbilitySlotsController.GetExecutor(context.Metadata);
            var counters = AbilitySlotsController.GetOwner(ability).GetExtension<TurnActionCounters>();
            if (PawnBasicAttack.IsBasicAttack(ability))
                counters.AddAttack();
            else
                counters.AddSkill();
        }
    }
}
