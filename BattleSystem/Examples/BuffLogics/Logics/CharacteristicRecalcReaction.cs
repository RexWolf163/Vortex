using System;
using System.Linq;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Examples.Battle.Model.Enums;
using Vortex.BattleSystem.Examples.BuffLogics.Controllers;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.ImpactRules.Model;

namespace Vortex.BattleSystem.Examples.BuffLogics.Logics
{
    /// <summary>
    /// Реакция Наблюдателя «состав черт меняется»: на наложение, снятие, отключение или включение черты ставит пересчёт
    /// характеристик пешки. Служебная логика пакета: в слот-списки не входит, один общий экземпляр.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Расхождений не ищет и ставит пересчёт всегда: в этом кадре новая черта ещё не действует, а снимаемая —
    /// ещё действует. Пересчёт стоит в очереди следом и видит уже новый состав.</item>
    /// <item>Наложение и снятие — повод, только если их эффекты исполнены: отклонённое состав не меняет. Поэтому снятие
    /// погашенного баффа отклонять нельзя: поправку он уже не даёт, а записанная характеристика останется с ней до
    /// следующей смены состава черт или входа в «бой».</item>
    /// <item>Вне «боя» и при рождении пешек молчит: расхождения, накопленные до боя, сверяет
    /// <see cref="CharacteristicRecalcController"/> на входе в него.</item>
    /// </list>
    /// </remarks>
    internal sealed class CharacteristicRecalcReaction : SlotLogic
    {
        /// <summary>Общий экземпляр</summary>
        internal static readonly CharacteristicRecalcReaction Instance = new();

        private CharacteristicRecalcReaction()
        {
        }

        /// <inheritdoc />
        public override Type SourceType => null;

        /// <inheritdoc />
        public override Type TargetType => null;

        /// <inheritdoc />
        public override string Description => "Состав черт меняется — пересчитать характеристики (служебная логика баффов).";

        /// <summary>Поставить пересчёт на пешек, чей состав черт меняет этот корень</summary>
        /// <param name="context">Вход реакции; хозяин — носитель службы баффов</param>
        /// <exception cref="InvalidOperationException">Бой отклонил корень пересчёта</exception>
        protected override void ExecuteReaction(in ReactionContext context)
        {
            if (!ChangesTraits(in context) || BattleBus.Data.State != BattleState.Battle ||
                ExampleRosterPhases.Birth.Equals(context.Metadata.Phase))
                return;
            CharacteristicRecalcController.Place(context.Owner, context.Metadata.ActualTargets);
        }

        private static bool ChangesTraits(in ReactionContext context) => context.Metadata.CallKind switch
        {
            CallKinds.ApplyEffects or CallKinds.RemoveEffects => context.Root.Metadata.Journal.Any(record =>
                record.Tags.Contains(JournalTags.EffectsExecuted)),
            CallKinds.Disable or CallKinds.Enable => true,
            _ => false
        };
    }
}
