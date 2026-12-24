using System;
using Vortex.BattleSystem.Examples.AbilityLogics.Controllers;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.ImpactRules.Model.Enums;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Logics
{
    /// <summary>
    /// Реакция Наблюдателя «запуск начал расчёт»: на корневом кадре первого шага вносит запуск в список идущих и помечает
    /// предрасчёты устаревшими. Служебная логика пакета: в слот-списки не входит, один общий экземпляр.
    /// </summary>
    /// <remarks>
    /// Первый шаг узнаётся по данным постановщика — их ставит только план способности. Проба не учитывается: бой она не
    /// меняет. Факта на шине боя нет: он нёс бы действие с журналами всех его корней тому, кто копит факты. Исключение
    /// подписчика «предрасчёты устарели» в расчёт не уходит — бой уходит в «Отказ».
    /// </remarks>
    internal sealed class LaunchStepSignal : SlotLogic
    {
        /// <summary>Общий экземпляр</summary>
        internal static readonly LaunchStepSignal Instance = new();

        private LaunchStepSignal()
        {
        }

        /// <inheritdoc />
        public override Type SourceType => null;

        /// <inheritdoc />
        public override Type TargetType => null;

        /// <inheritdoc />
        public override string Description => "Сообщить, что запуск начал расчёт (служебная логика способностей).";

        /// <summary>Сообщить о запуске, если кадр — корень первого шага, а расчёт боевой</summary>
        /// <param name="context">Вход реакции</param>
        protected override void ExecuteReaction(in ReactionContext context)
        {
            var metadata = context.Metadata;
            if (!ReferenceEquals(context.Root.Metadata, metadata) || metadata.Executor is not TraitInstance ability)
                return;

            if (AbilityJournal.FindPlacementRecord(metadata)?.Content is not ForecastData { IsLaunch: true })
                return;
            var action = context.Root.Action;
            if (action.Kind != CalculationKind.Live)
                return;

            BattleEntryController.Run($"начало запуска {ability}", () =>
            {
                LaunchWatchController.Add(ability, action);
                AbilityForecastController.Outdate();
            });
        }
    }
}
