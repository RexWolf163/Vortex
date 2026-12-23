using System.Collections.Generic;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.Core.ImpactWaveSystem.Model;

namespace Vortex.BattleSystem.ImpactRules.Controllers
{
    /// <summary>
    /// Список полей пешки для ImpactWave: один обход всех полей пешки (параметры, собственные поля каждого носителя набора,
    /// наборы счётчиков идущих действий) и пересборка опубликованного списка. Когда
    /// публиковать (вне кадра; изменения изнутри кадра — в делегате текущего корня), решают команды и делегат.
    /// </summary>
    internal static class PawnFieldController
    {
        /// <summary>Все поля пешки по текущим записям набора и наборам счётчиков — в порядке публикации</summary>
        internal static IEnumerable<ImpactField> EnumerateFields(this BasePawn pawn)
        {
            foreach (var field in pawn.ParameterFields)
                yield return field;
            foreach (var entry in pawn.CarrierEntries)
            foreach (var field in entry.Carrier.ManagedFields)
                yield return field;

            foreach (var counters in pawn.CounterSets)
            foreach (var field in counters.Fields)
                yield return field;
        }

        /// <summary>Пересобрать список полей пешки для ImpactWave и заменить его целиком. Только вне кадра</summary>
        internal static void RebuildFields(this BasePawn pawn) =>
            pawn.FieldArray = new List<ImpactField>(pawn.EnumerateFields()).ToArray();
    }
}
