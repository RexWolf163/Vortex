using System;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Model
{
    /// <summary>
    /// Факт боя: первый шаг боевого запуска — его предрасчёт — начал расчёт. Один на запуск; у пробы и у запроса
    /// предрасчёта его нет.
    /// </summary>
    internal sealed class LaunchStepStarted
    {
        /// <summary>Запуск начался</summary>
        /// <param name="ability">Способность</param>
        /// <param name="action">Действие запуска</param>
        /// <exception cref="ArgumentNullException">Нет способности или действия</exception>
        internal LaunchStepStarted(TraitInstance ability, BattleAction action)
        {
            Ability = ability ?? throw new ArgumentNullException(nameof(ability));
            Action = action ?? throw new ArgumentNullException(nameof(action));
        }

        /// <summary>Способность</summary>
        internal TraitInstance Ability { get; }

        /// <summary>Действие запуска; у запуска из логики — общее с тем, кто его начал</summary>
        internal BattleAction Action { get; }
    }
}
