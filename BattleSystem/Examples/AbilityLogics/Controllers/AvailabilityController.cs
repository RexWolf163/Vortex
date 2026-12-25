using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.LogicBase.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.Traits.Controllers;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Controllers
{
    /// <summary>
    /// Можно ли применить способность и почему нет: отказ до волны, отказ принятому запуску, ответ из записей кадра
    /// предрасчёта — частей цены, влияний черт и запретов — и чтение вынесенного. Журнал не пишет, кадров не ставит.
    /// </summary>
    internal static class AvailabilityController
    {
        /// <summary>
        /// Ответ о доступности. Итог ресурса — <c>max(0, вниз до целого(сумма × (100 + Σ проценты) / 100 + Σ единицы))</c>;
        /// влияния на ресурс, которого нет в цене, не действуют. «Можно» — каждого ресурса хватает и нет ни отказа
        /// проверки запуска, ни запрета
        /// </summary>
        /// <param name="metadata">Метаданные кадра предрасчёта</param>
        /// <param name="ability">Способность: часть цены вправе назвать только она, влияние и запрет — любая черта</param>
        /// <param name="launchRefusal">Причина, по которой запуск уже невозможен; null — такой нет</param>
        /// <returns>Причина отказа — отказ проверки запуска, затем первый запрет, затем «не хватает ресурса»</returns>
        /// <exception cref="InvalidOperationException">
        /// Две части цены одного ресурса, часть цены от чужого автора, запрет без причины или чужое содержимое под меткой
        /// </exception>
        internal static AvailabilityAnswer Calculate(CallMetadata metadata, TraitInstance ability, string launchRefusal)
        {
            var influences = AbilityJournal.Read<PriceInfluence>(metadata, ExampleJournalTags.AbilityPriceShift);
            var lines = new List<PriceLine>();
            foreach (var part in AbilityJournal.ReadOwn<PricePart>(metadata, ExampleJournalTags.AbilityPrice, ability))
            {
                if (lines.Exists(line => IsSameResource(line.Resource, part.Resource)))
                    throw new InvalidOperationException(
                        $"Цена способности: ресурс «{part.Resource}» назван двумя логиками цены.");
                var total = GetTotal(part, influences);
                lines.Add(new PriceLine(part.Resource, total, total <= part.Available));
            }

            var forbidden = AbilityJournal.Read<string>(metadata, ExampleJournalTags.AbilityForbidden);
            if (forbidden.Exists(string.IsNullOrEmpty))
                throw new InvalidOperationException("Запрет применения без ключа причины.");
            if (launchRefusal != null)
                return AvailabilityAnswer.Refused(launchRefusal, lines);
            if (forbidden.Count > 0)
                return AvailabilityAnswer.Refused(forbidden[0], lines);
            return lines.TrueForAll(line => line.IsEnough)
                ? AvailabilityAnswer.Allowed(lines)
                : AvailabilityAnswer.Refused(AbilityRefusalReasons.NotEnough, lines);
        }

        /// <summary>
        /// Почему способность нельзя запустить уже сейчас, ещё до волны предрасчёта: отказала проверка запуска, или для
        /// одного из выборов игрока она никого не разрешила. Цены и запретов черт здесь ещё нет
        /// </summary>
        /// <remarks>
        /// Проверка судит о пешках, а не о сочетании выбранных: сочетание запрещает черта в волне. Проверка, которая
        /// запретит сочетание сама, здесь этого не покажет: пробу с ним она отклонит, и просивший получит исключение.
        /// </remarks>
        /// <param name="ability">Способность</param>
        /// <param name="selectable">Допустимые цели видов, которые выбирает игрок</param>
        /// <param name="narrowed">Они же, суженные до разрешённых пешек; отказала проверка — без сужения</param>
        /// <returns>Ключ причины; null — нужна волна</returns>
        internal static string FindRequestRefusal(TraitInstance ability, TargetsByKind selectable,
            out TargetsByKind narrowed)
        {
            var candidates = new List<ExamplePawn>();
            foreach (var group in selectable.Groups)
                TargetsController.AddMissing(candidates, group.Pawns);

            narrowed = selectable;
            var answer = ability.CheckLaunch(candidates);
            if (!answer.IsAllowed)
                return answer.ReasonKey;

            narrowed = TargetsController.Narrow(selectable, answer.AllowedTargets);
            var kinds = AbilitySlotsController.GetComposition(ability).TargetKinds;
            return TargetsController.GetSelections(narrowed, kinds).TrueForAll(selection => selection.Pawns.Count > 0)
                ? null
                : AbilityRefusalReasons.NoTarget;
        }

        /// <summary>
        /// Почему запуск, принятый раньше, уже невозможен: пока его первый корень ждал очереди, герой мог пасть, а
        /// выбранная цель — выпасть из вида, за который её выбрали. Решают проверка запуска самой способности и виды цели
        /// </summary>
        /// <param name="ability">Способность</param>
        /// <param name="resolved">Цели, определённые при запуске</param>
        /// <returns>Ключ причины; null — запуск по-прежнему возможен</returns>
        internal static string FindLaunchRefusal(TraitInstance ability, TargetsByKind resolved)
        {
            var kinds = AbilitySlotsController.GetComposition(ability).TargetKinds;
            var chosen = TargetsController.GetPlayerChoice(kinds, resolved);
            var answer = ability.CheckLaunch(chosen);
            if (!answer.IsAllowed)
                return answer.ReasonKey;
            var allowed = TargetsController.GetAllowed(AbilitySlotsController.GetOwner(ability), kinds);
            return chosen.TrueForAll(pawn => TargetsController.Contains(answer.AllowedTargets, pawn) &&
                                             TargetsController.IsStillAllowed(pawn, kinds, resolved, allowed))
                ? null
                : AbilityRefusalReasons.NoTarget;
        }

        /// <summary>Вынесенный ответ из журнала кадра предрасчёта</summary>
        /// <remarks>
        /// Ответ окончательный: часть цены, влияние или запрет, записанные после него, уже не подействуют, поэтому такая
        /// запись — исключение. Её автору нужен приоритет выше, чем у «итога доступности».
        /// </remarks>
        /// <param name="metadata">Метаданные кадра предрасчёта</param>
        /// <returns>Ответ; null — его ещё не вынесли</returns>
        /// <exception cref="InvalidOperationException">
        /// Ответов больше одного, ответ лежит под чужой меткой, или после него записаны цена, влияние или запрет
        /// </exception>
        internal static AvailabilityAnswer FindAnswer(CallMetadata metadata)
        {
            AvailabilityAnswer answer = null;
            foreach (var record in metadata.Journal)
            {
                var isAllowed = AbilityJournal.HasTag(record, ExampleJournalTags.AbilityAllowed);
                if (!isAllowed && !AbilityJournal.HasTag(record, ExampleJournalTags.AbilityRefused))
                {
                    if (answer != null && IsAnswerSource(record))
                        throw new InvalidOperationException(
                            $"Предрасчёт: {record.Author.Carrier} меняет цену или запрещает применение уже после ответа — " +
                            "приоритет этой реакции должен быть выше, чем у «итога доступности».");
                    continue;
                }

                if (answer != null)
                    throw new InvalidOperationException("Предрасчёт: ответов о доступности больше одного — «итог " +
                                                        "доступности» стоит в способности дважды.");
                answer = AbilityJournal.GetContent<AvailabilityAnswer>(metadata,
                    isAllowed ? ExampleJournalTags.AbilityAllowed : ExampleJournalTags.AbilityRefused, record);
                if (answer.IsAllowed != isAllowed)
                    throw new InvalidOperationException(
                        "Предрасчёт: ответ о доступности лежит под меткой другого ответа.");
            }

            return answer;
        }

        /// <summary>Запись, из которой складывается ответ: часть цены, влияние или запрет</summary>
        private static bool IsAnswerSource(JournalRecord record) =>
            AbilityJournal.HasTag(record, ExampleJournalTags.AbilityPrice) ||
            AbilityJournal.HasTag(record, ExampleJournalTags.AbilityPriceShift) ||
            AbilityJournal.HasTag(record, ExampleJournalTags.AbilityForbidden);

        private static long GetTotal(PricePart part, List<PriceInfluence> influences)
        {
            long percent = 100;
            long units = 0;
            foreach (var influence in influences)
            {
                if (!IsSameResource(influence.Resource, part.Resource))
                    continue;
                percent += influence.Percent;
                units += influence.Units;
            }

            return Math.Max(0, checked(FloorDivide(part.Sum * percent, 100) + units));
        }

        /// <summary>Деление с округлением вниз: у отрицательного числа — от нуля, а не к нулю</summary>
        private static long FloorDivide(long value, long divisor)
        {
            var quotient = value / divisor;
            return value % divisor < 0 ? quotient - 1 : quotient;
        }

        private static bool IsSameResource(string left, string right) =>
            string.Equals(left, right, StringComparison.Ordinal);
    }
}
