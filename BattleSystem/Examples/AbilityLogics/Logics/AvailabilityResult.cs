using System;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.AbilityLogics.Controllers;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.LogicBase.Logics;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Controllers;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Logics
{
    /// <summary>
    /// Реакция «итог доступности»: выносит ответ волны предрасчёта своей способности. При запуске после «можно» ставит
    /// дочерний кадр «оплата» — и у бесплатной способности тоже.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Приоритет — 400: черты, которые меняют цену или запрещают применение, отвечают раньше, со строго большим
    /// приоритетом, выбор случайных целей — позже (200). В способности стоит ровно одна.</item>
    /// <item>При запуске она заново спрашивает проверку запуска своей способности: пока первый корень ждал очереди, герой
    /// мог пасть, а выбранная цель — выпасть из вида. Отказ проверки — «нельзя» без оплаты. Проверка получает только
    /// выбранные цели; данных запускающего у неё в этот раз нет.</item>
    /// <item>«Можно» в журнале ещё не значит «оплачено»: кадр «оплата» идёт следом, и предел волны может оборвать корень
    /// между ними. Удара после этого не будет: план оборванного запуска больше не спрашивают.</item>
    /// </list>
    /// </remarks>
    [Serializable, Preserve]
    public sealed partial class AvailabilityResult : GameReaction, IFrameRequirement
    {
        /// <summary>Предрасчёт</summary>
        string IFrameRequirement.RequiredFrameKind => ExampleCallKinds.AbilityForecast;

        /// <summary>После черт, которые меняют цену, и до выбора случайных целей</summary>
        int IFrameRequirement.RequiredPriority => 400;

        /// <summary>Источник — любой</summary>
        public override Type SourceType => null;

        /// <summary>Цели — любые</summary>
        public override Type TargetType => null;

        /// <summary>Описание реакции</summary>
        public override string Description => "Ответ «можно» или «нельзя» с итогом цены; при запуске — оплата.";

        /// <summary>Записать ответ и при разрешённом запуске поставить оплату</summary>
        /// <param name="context">Вход реакции основы</param>
        /// <param name="own">Своя способность</param>
        /// <exception cref="InvalidOperationException">
        /// Ответ в кадре уже есть, записи цены противоречивы, или основа отклонила запись либо кадр
        /// </exception>
        protected override void Respond(in ReactionContext context, TraitInstance own)
        {
            if (!ReferenceEquals(context.Metadata.Executor, own))
                return;
            if (AvailabilityController.FindAnswer(context.Metadata) != null)
                throw new InvalidOperationException($"{own}: в способности больше одного «итога доступности».");

            var data = AbilityJournal.GetPlacementData<ForecastData>(context.Metadata);
            var answer = AvailabilityController.Calculate(context.Metadata, own,
                data.IsLaunch ? AvailabilityController.FindLaunchRefusal(own, data.Targets) : null);
            AbilityJournal.Write(context.Metadata,
                answer.IsAllowed ? ExampleJournalTags.AbilityAllowed : ExampleJournalTags.AbilityRefused, answer);
            if (!answer.IsAllowed || !data.IsLaunch)
                return;
            if (!ChildFrameController.RequestChildFrame(context, own, ExampleCallKinds.AbilityPayment,
                    new[] { AbilitySlotsController.GetOwner(own) }, null))
                throw new InvalidOperationException($"{own}: основа отклонила кадр «оплата».");
        }
    }
}
