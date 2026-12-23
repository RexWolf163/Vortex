using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Core.ImpactWaveSystem.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Controllers
{
    /// <summary>
    /// Итоги удара из журнала: строка на каждую цель, до которой удар дошёл, и сверка записанного урона с изменением
    /// здоровья. Только читает; сводку применения из этих строк собирает план.
    /// </summary>
    internal static class HitSummaryController
    {
        /// <summary>
        /// Итоги одного удара по его целям — из меток «попал», «увернулась», «крит» и «снято». Цель без метки исхода
        /// пропускается: она пала раньше, чем удар до неё дошёл
        /// </summary>
        /// <remarks>
        /// Исход объявляет только сама способность. Кадр уже закрыт, поэтому видны записи реакций с любым приоритетом
        /// </remarks>
        /// <param name="metadata">Метаданные корня удара</param>
        /// <param name="ability">Способность — исполнитель корня</param>
        /// <param name="hitNumber">Номер удара, с 1</param>
        /// <exception cref="InvalidOperationException">
        /// Исход записал чужой автор, у цели два исхода, или у попадания нет ровно одной записи о снятом здоровье
        /// </exception>
        internal static List<HitSummaryRow> ReadRows(CallMetadata metadata, TraitInstance ability, int hitNumber)
        {
            var landed = AbilityJournal.ReadOwn<ExamplePawn>(metadata, ExampleJournalTags.HitLanded, ability);
            var evaded = AbilityJournal.ReadOwn<ExamplePawn>(metadata, ExampleJournalTags.HitEvaded, ability);
            var critical = AbilityJournal.ReadOwn<ExamplePawn>(metadata, ExampleJournalTags.HitCrit, ability);
            var dealt = AbilityJournal.ReadOwn<HealthDealt>(metadata, ExampleJournalTags.HitDealt, ability);
            var rows = new List<HitSummaryRow>(landed.Count + evaded.Count);
            foreach (var actual in metadata.ActualTargets)
            {
                var target = (ExamplePawn)actual;
                var landings = landed.FindAll(pawn => ReferenceEquals(pawn, target)).Count;
                var evasions = evaded.FindAll(pawn => ReferenceEquals(pawn, target)).Count;
                if (landings + evasions == 0)
                    continue;
                if (landings + evasions > 1)
                    throw new InvalidOperationException(
                        $"Удар {hitNumber}: у цели {target} больше одного исхода — её задели две логики удара.");
                if (evasions == 1)
                {
                    rows.Add(new HitSummaryRow(hitNumber, target, false, false, 0, false));
                    continue;
                }

                var results = dealt.FindAll(row => ReferenceEquals(row.Target, target));
                if (results.Count != 1)
                    throw new InvalidOperationException(
                        $"Удар {hitNumber}: по цели {target} записей о снятом здоровье {results.Count}, а нужна одна — " +
                        "в способности должен стоять один «итог удара».");
                rows.Add(new HitSummaryRow(hitNumber, target, true, TargetsController.Contains(critical, target),
                    results[0].Dealt, results[0].IsLethal));
            }

            return rows;
        }

        /// <summary>
        /// Сверить записи о снятом здоровье с его изменением в том же кадре: реакция, которая правит здоровье после
        /// «итога удара», оставила бы вампиризму и сводке ударов чужое число
        /// </summary>
        /// <remarks>Только для проб: журналов кадров с изменениями полей у боевого действия нет</remarks>
        /// <param name="frame">Закрытый кадр пробы; без ударов — сверять нечего</param>
        /// <exception cref="InvalidOperationException">Записано одно, а снято другое</exception>
        internal static void CheckDealt(ImpactFrameRecord frame)
        {
            foreach (var row in AbilityJournal.Read<HealthDealt>((CallMetadata)frame.Metadata,
                         ExampleJournalTags.HitDealt))
            {
                var health = row.Target.GetParameter(ExampleParameterKeys.Hp).Value;
                long dealt = 0;
                foreach (var change in frame.Changes)
                    if (ReferenceEquals(change.Field, health))
                        dealt = HitController.GetDealt(change.ValueBefore, change.ValueAfter - change.ValueBefore);
                if (dealt != row.Dealt)
                    throw new InvalidOperationException(
                        $"Удар по {row.Target}: записано снятое здоровье {row.Dealt}, а снято {dealt} — реакция меняет " +
                        "урон уже после «итога удара», её приоритет должен быть выше.");
            }
        }
    }
}
