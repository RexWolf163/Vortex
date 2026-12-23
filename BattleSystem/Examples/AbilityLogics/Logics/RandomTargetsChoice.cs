using System;
using System.Collections.Generic;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.AbilityLogics.Controllers;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.LogicBase.Logics;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Core.ImpactWaveSystem.Bus;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Logics
{
    /// <summary>
    /// Реакция «выбор случайных целей»: при запуске после ответа «можно» выбирает цели случайных видов способности и
    /// пишет их в журнал. В пробе запуска берёт всех возможных, без броска, и рядом пишет долю вида. В запросе называет,
    /// сколько целей достанется каждому такому виду.
    /// </summary>
    /// <remarks>Приоритет — 200, позже «итога доступности». Стоит в способности со случайным видом цели, одна.</remarks>
    [Serializable, Preserve]
    public sealed partial class RandomTargetsChoice : GameReaction, IFrameRequirement
    {
        /// <summary>Предрасчёт</summary>
        string IFrameRequirement.RequiredFrameKind => ExampleCallKinds.AbilityForecast;

        /// <summary>После «итога доступности»</summary>
        int IFrameRequirement.RequiredPriority => 200;

        /// <summary>Источник — любой</summary>
        public override Type SourceType => null;

        /// <summary>Цели — любые</summary>
        public override Type TargetType => null;

        /// <summary>Описание реакции</summary>
        public override string Description => "Запуск разрешён — выбрать цели случайных видов.";

        /// <summary>Выбрать случайные цели или назвать их число</summary>
        /// <param name="context">Вход реакции основы</param>
        /// <param name="own">Своя способность</param>
        /// <exception cref="InvalidOperationException">
        /// Ответа о доступности ещё нет, или основа отклонила запись
        /// </exception>
        protected override void Respond(in ReactionContext context, TraitInstance own)
        {
            if (!ReferenceEquals(context.Metadata.Executor, own))
                return;

            var answer = AvailabilityController.FindAnswer(context.Metadata) ?? throw new InvalidOperationException(
                $"{own}: случайные цели выбирают до ответа о доступности — проверьте приоритеты реакций.");
            var data = AbilityJournal.GetPlacementData<ForecastData>(context.Metadata);
            var hero = AbilitySlotsController.GetOwner(own);
            var kinds = AbilitySlotsController.GetComposition(own).TargetKinds;
            if (!data.IsLaunch)
            {
                foreach (var group in TargetsController.SampleRandom(hero, kinds, data.Targets))
                    AbilityJournal.Write(context.Metadata, ExampleJournalTags.AbilityForecast,
                        new ImpactNumber(group.Kind, null, ImpactNumberKeys.TargetCount, null, group.Pawns.Count));
                return;
            }

            if (!answer.IsAllowed)
                return;
            var shares = new List<RandomShare>();
            var groups = ImpactWaveBus.IsPreviewRead
                ? TargetsController.GetCandidates(hero, kinds, data.Targets, out shares)
                : TargetsController.PickRandom(hero, kinds, data.Targets);
            foreach (var group in groups)
                AbilityJournal.Write(context.Metadata, ExampleJournalTags.AbilityRandomTargets, group);
            foreach (var share in shares)
                AbilityJournal.Write(context.Metadata, ExampleJournalTags.AbilityRandomShare, share);
        }
    }
}
