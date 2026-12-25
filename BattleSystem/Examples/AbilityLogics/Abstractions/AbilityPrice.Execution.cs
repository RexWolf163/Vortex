using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.AbilityLogics.Controllers;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Logics;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Abstractions
{
    /// <summary>
    /// Общий ход цены: в кадре предрасчёта записать свою часть, в кадре «оплата» списать итог из ответа той же волны.
    /// Для показа — итог из последнего предрасчёта.
    /// </summary>
    public abstract partial class AbilityPrice : IAnsweredKindsRequirement, IAbilityValueSource
    {
        IReadOnlyList<string> IAnsweredKindsRequirement.RequiredKinds => RequiredKinds;

        /// <summary>
        /// Итог цены из последнего предрасчёта; предрасчёта нет или отказ вынесен раньше цены — своя часть, без влияний
        /// </summary>
        void IAbilityValueSource.CollectValues(TraitInstance ability, List<AbilityValue> values)
        {
            var line = FindLine(AbilityForecastController.Get(ability)?.Answer);
            AbilityValuesController.AddWhole(values, this,
                line?.Total ?? GetPart(ability, AbilitySlotsController.GetOwner(ability)).Sum);
        }

        /// <summary>Предрасчёт и оплата; наследник добавляет свои виды</summary>
        private protected virtual IReadOnlyList<string> RequiredKinds =>
            new[] { ExampleCallKinds.AbilityForecast, ExampleCallKinds.AbilityPayment };

        /// <summary>Источник — пешка образца</summary>
        public sealed override Type SourceType => typeof(ExamplePawn);

        /// <summary>Цель — пешка образца: владелец способности</summary>
        public sealed override Type TargetType => typeof(ExamplePawn);

        /// <summary>Шаг цены по виду кадра</summary>
        /// <param name="context">Вход капсулы</param>
        /// <exception cref="InvalidOperationException">
        /// Цель кадра — не владелец способности, или в ответе волны нет строки своего ресурса
        /// </exception>
        /// <exception cref="NotSupportedException">Вид обращения цене не подходит</exception>
        protected sealed override void ExecuteCapsule(in CapsuleContext context)
        {
            var ability = AbilitySlotsController.GetExecutor(context.Metadata);
            var owner = AbilitySlotsController.GetOwner(ability);
            if (!ReferenceEquals(context.Target, owner))
                throw new InvalidOperationException(
                    $"Цена способности {ability}: цель кадра {context.Target} — не владелец {owner}.");

            switch (context.Metadata.CallKind)
            {
                case ExampleCallKinds.AbilityForecast:
                    AbilityJournal.Write(context.Metadata, ExampleJournalTags.AbilityPrice, GetPart(ability, owner));
                    break;
                case ExampleCallKinds.AbilityPayment:
                    // Итог 0 списывать нечем: проверка остатка в Pay к нему не относится
                    var line = GetLine(context);
                    if (line.Total > 0)
                        Pay(line, ability, context);
                    break;
                default:
                    ExecuteOther(ability, context);
                    break;
            }
        }

        /// <summary>Шаг цены в кадре другого вида; по умолчанию — отказ</summary>
        /// <param name="ability">Способность</param>
        /// <param name="context">Вход капсулы; цель — владелец способности</param>
        /// <exception cref="NotSupportedException">Вид обращения цене не подходит</exception>
        private protected virtual void ExecuteOther(TraitInstance ability, in CapsuleContext context) =>
            throw new NotSupportedException(
                $"Цена {GetType().Name} не отвечает на вид обращения «{context.Metadata.CallKind}».");

        /// <summary>Строка своего ресурса из ответа волны; ответ лежит в журнале корня, а не дочернего кадра</summary>
        private PriceLine GetLine(in CapsuleContext context)
        {
            var answer = AvailabilityController.FindAnswer(context.Root.Metadata);
            var line = answer is { IsAllowed: true } ? FindLine(answer) : null;
            return line ?? throw new InvalidOperationException(
                $"Оплата: в ответе волны нет разрешённой строки ресурса «{Resource}».");
        }

        /// <summary>Строка своего ресурса; ответа или строки в нём нет — null</summary>
        private PriceLine FindLine(AvailabilityAnswer answer)
        {
            if (answer == null)
                return null;
            foreach (var line in answer.Lines)
                if (string.Equals(line.Resource, Resource, StringComparison.Ordinal))
                    return line;
            return null;
        }
    }
}
