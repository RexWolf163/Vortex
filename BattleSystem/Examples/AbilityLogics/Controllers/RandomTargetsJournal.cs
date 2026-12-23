using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Controllers
{
    /// <summary>
    /// Записи о случайных целях из журнала корня предрасчёта: состав и доля каждого случайного вида. Только читает и
    /// сверяет; пишет их <see cref="Logics.RandomTargetsChoice"/>, а подбирает цели <see cref="TargetsController"/>.
    /// </summary>
    internal static class RandomTargetsJournal
    {
        /// <summary>Случайные цели, которые выбрала сама способность, — по строке на каждый её случайный вид</summary>
        /// <param name="metadata">Метаданные корня предрасчёта, разрешившего запуск</param>
        /// <param name="ability">Способность</param>
        /// <param name="kinds">Виды цели способности без повторов</param>
        /// <exception cref="InvalidOperationException">
        /// Цели записала не сама способность, вид записи — не её случайный вид, или у случайного вида нет ровно одной
        /// записи
        /// </exception>
        internal static List<TargetGroup> ReadTargets(CallMetadata metadata, TraitInstance ability,
            IReadOnlyList<TargetKind> kinds)
        {
            var groups = AbilityJournal.ReadOwn<TargetGroup>(metadata, ExampleJournalTags.AbilityRandomTargets, ability);

            var matched = 0;
            foreach (var kind in kinds)
            {
                if (kind.Choice != TargetChoice.Random)
                    continue;
                var found = groups.FindAll(group => group.Kind == kind.GetType()).Count;
                if (found != 1)
                    throw new InvalidOperationException($"{ability}: записей о целях вида {kind.GetType().Name} {found}, " +
                                                        "а нужна одна — проверьте «выбор случайных целей».");
                matched++;
            }

            return matched == groups.Count
                ? groups
                : throw new InvalidOperationException(
                    $"{ability}: в журнале есть случайные цели вида, которого у способности нет.");
        }

        /// <summary>Доли случайных видов, которые записала сама способность; в бою и без случайных видов — пусто</summary>
        /// <param name="metadata">Метаданные корня предрасчёта, разрешившего запуск</param>
        /// <param name="ability">Способность</param>
        /// <exception cref="InvalidOperationException">
        /// Долю или цели записала не сама способность, у вида две доли, или возможных целей в доле не столько, сколько
        /// записано
        /// </exception>
        internal static List<RandomShare> ReadShares(CallMetadata metadata, TraitInstance ability)
        {
            var groups = AbilityJournal.ReadOwn<TargetGroup>(metadata, ExampleJournalTags.AbilityRandomTargets, ability);
            var shares = AbilityJournal.ReadOwn<RandomShare>(metadata, ExampleJournalTags.AbilityRandomShare, ability);
            foreach (var share in shares)
            {
                if (shares.FindAll(other => other.Kind == share.Kind).Count > 1)
                    throw new InvalidOperationException(
                        $"{ability}: долю случайного вида {share.Kind.Name} записали дважды.");
                var isMatched = false;
                foreach (var group in groups)
                    isMatched |= group.Kind == share.Kind && group.Pawns.Count == share.Total;
                if (!isMatched)
                    throw new InvalidOperationException(
                        $"{ability}: доля вида {share.Kind.Name} — из {share.Total}, а целей столько не записано.");
            }

            return shares;
        }
    }
}
