using System;
using System.Collections.Generic;
using System.Linq;
using Vortex.BattleSystem.Examples.BattleUi.Models;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Core.ImpactWaveSystem.Model;

namespace Vortex.BattleSystem.Examples.BattleUi.View.Show
{
    /// <summary>
    /// Перевод журналов расчёта в показ: что случилось со здоровьем и баффами пешек, кадр за кадром
    /// </summary>
    internal static class BattleShowReader
    {
        /// <summary>Событие со здоровьем одной пешки в одном кадре</summary>
        private readonly struct FrameHit
        {
            internal readonly ExamplePawn Pawn;
            internal readonly HitOutcome Outcome;

            /// <summary>Изменение здоровья со знаком, ×100</summary>
            internal readonly long Change;

            private readonly bool _isCritical;

            internal FrameHit(ExamplePawn pawn, HitOutcome outcome, long change, bool isCritical)
            {
                Pawn = pawn;
                Outcome = outcome;
                Change = change;
                _isCritical = isCritical;
            }

            internal PawnHit ToPawnHit(string buffId = null) =>
                new(Outcome, checked((int)(Math.Abs(Change) / FixedPoint.Scale)), _isCritical, buffId);
        }

        /// <summary>
        /// Способность применена: дошла до оплаты. Нет — волна применения ответила «нельзя», показывать нечего
        /// </summary>
        /// <param name="launch">Запуск; читается внутри события о его завершении</param>
        internal static bool IsApplied(AbilityLaunch launch)
        {
            foreach (var root in launch.Action.RootLogs)
            foreach (var frame in root.Frames)
                if (((CallMetadata)frame.Metadata).CallKind == ExampleCallKinds.AbilityPayment)
                    return true;
            return false;
        }

        /// <summary>
        /// Показ завершённого применения. Цели — пешки, по которым есть попадание, и пешки, которых применение коснулось
        /// иначе: наложен или снят бафф, поддержка здоровья не изменила. Плата здоровьем и вампиризм применившего —
        /// его своё изменение, а не попадание
        /// </summary>
        /// <param name="launch">Запуск; читается внутри события о его завершении — позже журналов у него нет</param>
        internal static AbilityShow Read(AbilityLaunch launch)
        {
            var caster = (ExamplePawn)launch.Owner;
            var healths = CollectHealths();
            var targets = new List<AbilityShowTarget>();
            var touched = new HashSet<ExamplePawn>();
            var ownChange = 0L;
            var ownHeal = 0L;
            foreach (var root in launch.Action.RootLogs)
            {
                foreach (var frame in root.Frames)
                {
                    var metadata = (CallMetadata)frame.Metadata;
                    foreach (var hit in ReadHits(frame, metadata, healths))
                    {
                        var isPayment = metadata.CallKind == ExampleCallKinds.AbilityPayment;
                        var isReturn = metadata.CallKind == ExampleCallKinds.AfterHit && hit.Change > 0;
                        if (hit.Pawn == caster && (isPayment || isReturn))
                        {
                            ownChange += hit.Change;
                            if (isReturn)
                                ownHeal += hit.Change;
                            continue;
                        }

                        var target = GetTarget(targets, hit.Pawn);
                        target.HealthChange += hit.Change;
                        target.HitList.Add(hit.ToPawnHit());
                    }

                    if (metadata.CallKind is CallKinds.Apply or CallKinds.Remove or ExampleCallKinds.AbilitySupport)
                        foreach (var actual in metadata.ActualTargets)
                        {
                            var pawn = (ExamplePawn)actual;
                            GetTarget(targets, pawn);
                            touched.Add(pawn);
                        }
                }

                foreach (var (pawn, change) in ReadBuffChanges(root))
                {
                    AddBuffChange(GetTarget(targets, pawn), change);
                    touched.Add(pawn);
                }
            }

            foreach (var target in targets)
            {
                target.Outcome = GetOutcome(target, touched.Contains(target.Pawn));
                if (target.HitList.Count == 0)
                    target.HitList.Add(new PawnHit(target.Outcome, 0));
            }

            return new AbilityShow(caster, launch.Ability.PresetId, targets.AsReadOnly(), ownChange, ownHeal);
        }

        /// <summary>Попадания завершённого корня хода, в порядке кадров</summary>
        /// <param name="log">Журнал корня</param>
        internal static List<(ExamplePawn Pawn, PawnHit Hit)> Read(ImpactRootLog log)
        {
            var healths = CollectHealths();
            var hits = new List<(ExamplePawn, PawnHit)>();
            foreach (var frame in log.Frames)
            {
                var metadata = (CallMetadata)frame.Metadata;
                var buffId = metadata.CallKind == ExampleCallKinds.PeriodicDamage
                    ? ((TraitInstance)metadata.Executor).PresetId
                    : null;
                foreach (var hit in ReadHits(frame, metadata, healths))
                    hits.Add((hit.Pawn, hit.ToPawnHit(buffId)));
            }

            return hits;
        }

        /// <summary>
        /// Изменения с баффами за корень: бафф лёг или не лёг, снят способностью, кончился. Своя замена такого же баффа и
        /// отказ погибшей пешке — не изменения
        /// </summary>
        /// <param name="log">Журнал корня</param>
        internal static List<(ExamplePawn Pawn, PawnBuffChange Change)> ReadBuffChanges(ImpactRootLog log)
        {
            var changes = new List<(ExamplePawn, PawnBuffChange)>();
            var rootKind = GetRootKind(log);
            foreach (var frame in log.Frames)
            {
                var metadata = (CallMetadata)frame.Metadata;
                if (metadata.Executor is not TraitInstance buff || GetBuffChange(frame, metadata, rootKind) is not { } kind)
                    continue;
                var pawn = (ExamplePawn)buff.Owner;
                if (kind != PawnBuffChangeKind.Rejected || GetHealth(pawn).Value.RealValue > 0)
                    changes.Add((pawn, new PawnBuffChange(buff.PresetId, kind)));
            }

            return changes;
        }

        /// <summary>Вид обращения, с которым корень поставлен; кадров нет — <c>null</c></summary>
        /// <param name="log">Журнал корня</param>
        internal static string GetRootKind(ImpactRootLog log) =>
            log.Frames.Count == 0 ? null : ((CallMetadata)log.Frames[0].Metadata).CallKind;

        private static PawnBuffChangeKind? GetBuffChange(ImpactFrameRecord frame, CallMetadata metadata, string rootKind)
        {
            switch (metadata.CallKind)
            {
                case CallKinds.Apply:
                    return HasTag(metadata, JournalTags.EffectsExecuted)
                        ? PawnBuffChangeKind.Applied
                        : PawnBuffChangeKind.Rejected;
                // Снятие с причиной — следствие гашения: о нём говорит кадр остатка
                case CallKinds.Remove when HasTag(metadata, JournalTags.EffectsExecuted) && !HasReason(metadata):
                    return PawnBuffChangeKind.Dispelled;
                // Остаток, обнулённый в корне наложения, — замена новым таким же баффом
                case ExampleCallKinds.BuffRemaining when rootKind != CallKinds.Apply:
                    return frame.Changes.Any(change => change.ValueBefore > 0 && change.ValueAfter <= 0)
                        ? PawnBuffChangeKind.Expired
                        : null;
                default:
                    return null;
            }
        }

        private static bool HasTag(CallMetadata metadata, string tag) =>
            metadata.Journal.Any(record => record.Tags.Contains(tag));

        /// <summary>У снятия названа причина</summary>
        private static bool HasReason(CallMetadata metadata) =>
            metadata.Journal.Any(record => record.Content is RemovalData { ReasonKey: not null });

        /// <summary>
        /// Одно изменение на бафф: наложение главнее отказа и конца срока. Бафф лёг первым ударом, а второй такой же
        /// отклонён — на экране он лёг
        /// </summary>
        private static void AddBuffChange(AbilityShowTarget target, PawnBuffChange change)
        {
            var index = target.BuffChangeList.FindIndex(known => known.BuffId == change.BuffId);
            if (index < 0)
                target.BuffChangeList.Add(change);
            else if (change.Kind != PawnBuffChangeKind.Rejected)
                target.BuffChangeList[index] = change;
        }

        /// <summary>
        /// Попадания кадра: сначала цели удара в порядке ударов — попал или увернулась, за ними остальные пешки, чьё
        /// здоровье в кадре изменилось
        /// </summary>
        private static List<FrameHit> ReadHits(ImpactFrameRecord frame, CallMetadata metadata,
            Dictionary<ImpactField, ExamplePawn> healths)
        {
            var changes = new Dictionary<ExamplePawn, long>();
            foreach (var change in frame.Changes)
                if (change.ValueAfter != change.ValueBefore && healths.TryGetValue(change.Field, out var pawn))
                    changes.Add(pawn, change.ValueAfter - change.ValueBefore);

            var criticals = new HashSet<object>();
            foreach (var record in metadata.Journal)
                if (record.Tags.Contains(ExampleJournalTags.HitCrit))
                    criticals.Add(record.Content);

            var hits = new List<FrameHit>();
            foreach (var record in metadata.Journal)
            foreach (var tag in record.Tags)
            {
                if (tag == ExampleJournalTags.HitEvaded)
                {
                    hits.Add(new FrameHit((ExamplePawn)record.Content, HitOutcome.Dodge, 0, false));
                }
                else if (tag == ExampleJournalTags.HitLanded)
                {
                    var struck = (ExamplePawn)record.Content;
                    var isCritical = criticals.Contains(struck);
                    hits.Add(changes.Remove(struck, out var change)
                        ? FromChange(struck, change, isCritical)
                        : new FrameHit(struck, HitOutcome.NoDamage, 0, isCritical));
                }
            }

            foreach (var change in frame.Changes)
                if (healths.TryGetValue(change.Field, out var pawn) && changes.Remove(pawn, out var value))
                    hits.Add(FromChange(pawn, value, false));
            return hits;
        }

        private static FrameHit FromChange(ExamplePawn pawn, long change, bool isCritical) =>
            new(pawn, change < 0 ? HitOutcome.Damage : HitOutcome.Heal, change, isCritical);

        /// <summary>Исход цели: итог по здоровью; здоровье то же — по ударам и по тому, коснулось ли её остальное</summary>
        private static HitOutcome GetOutcome(AbilityShowTarget target, bool isTouched)
        {
            if (target.HealthChange != 0)
                return target.HealthChange < 0 ? HitOutcome.Damage : HitOutcome.Heal;
            if (target.HitList.Exists(hit => hit.Outcome != HitOutcome.Dodge))
                return HitOutcome.NoDamage;
            return isTouched ? HitOutcome.Affected : HitOutcome.Dodge;
        }

        private static AbilityShowTarget GetTarget(List<AbilityShowTarget> targets, ExamplePawn pawn)
        {
            foreach (var target in targets)
                if (target.Pawn == pawn)
                    return target;
            var added = new AbilityShowTarget(pawn);
            targets.Add(added);
            return added;
        }

        /// <summary>Поля здоровья всех пешек боя: по полю журнал кадра называет пешку</summary>
        private static Dictionary<ImpactField, ExamplePawn> CollectHealths()
        {
            var healths = new Dictionary<ImpactField, ExamplePawn>();
            foreach (var entry in BattleBus.Data.Index.All)
                healths.Add(GetHealth(entry.Pawn).Value, entry.Pawn);
            return healths;
        }

        private static Parameter GetHealth(ExamplePawn pawn) => pawn.GetParameter(ExampleParameterKeys.Hp);
    }
}
