using System.Collections.Generic;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.ImpactRules.Model.Runtime;
using Vortex.Core.Extensions.LogicExtensions;

namespace Vortex.BattleSystem.ImpactRules.Execution
{
    /// <summary>
    /// Доступность пешки — по ссылке в списке доступных пешек: в текущем списке владельца расчёта (на момент кадра;
    /// список не зарегистрирован — пешка недоступна) или в снимке. Почему пешки нет в списке — забота владельца расчёта.
    /// Проверка списка: без пустых и повторов.
    /// </summary>
    internal static class AvailabilityCheck
    {
        /// <summary>Пешка в текущем списке доступных пешек (по ссылке)</summary>
        internal static bool IsAvailable(BasePawn pawn) =>
            BaseState.Roster is { } roster && Contains(roster.Pawns, pawn);

        /// <summary>Пешка в списке (по ссылке)</summary>
        internal static bool Contains(IReadOnlyList<BasePawn> pawns, BasePawn pawn)
        {
            for (var i = 0; i < pawns.Count; i++)
                if (ReferenceEquals(pawns[i], pawn))
                    return true;
            return false;
        }

        /// <summary>
        /// Снимок списка доступных пешек: копия без пустых и повторов (по ссылке); нарушение — ошибка в лог и null
        /// </summary>
        internal static BasePawn[] Snapshot(IReadOnlyList<BasePawn> pawns)
        {
            var snapshot = new BasePawn[pawns.Count];
            var seen = new HashSet<BasePawn>(ReferenceEqualityComparer.Instance);
            for (var i = 0; i < snapshot.Length; i++)
            {
                var pawn = pawns[i];
                if (pawn == null || !seen.Add(pawn))
                {
                    BattleBaseTools.Error("Список доступных пешек содержит пустую пешку или повтор.");
                    return null;
                }

                snapshot[i] = pawn;
            }

            return snapshot;
        }
    }
}
