using System;
using Vortex.BattleSystem.Examples.AbilityLogics.Controllers;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.ImpactRules.Controllers;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Logics
{
    /// <summary>
    /// Реакция Наблюдателя «запуск начал расчёт»: на корневом кадре первого шага пишет факт боя. Служебная логика пакета: в
    /// слот-списки не входит, один общий экземпляр.
    /// </summary>
    /// <remarks>
    /// Первый шаг узнаётся по данным постановщика — их ставит только план способности. Из пробы факт наружу не уходит —
    /// это правило основы.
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

        /// <summary>Записать факт, если кадр — корень первого шага запуска</summary>
        /// <param name="context">Вход реакции</param>
        /// <exception cref="InvalidOperationException">Основа отклонила факт</exception>
        protected override void ExecuteReaction(in ReactionContext context)
        {
            var metadata = context.Metadata;
            if (!ReferenceEquals(context.Root.Metadata, metadata) || metadata.Executor is not TraitInstance ability)
                return;

            if (AbilityJournal.FindPlacementRecord(metadata)?.Content is not ForecastData { IsLaunch: true })
                return;
            if (!metadata.RecordFact(new LaunchStepStarted(ability, context.Root.Action)))
                throw new InvalidOperationException($"{ability}: основа отклонила факт о начале запуска.");
        }
    }
}
