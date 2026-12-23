using UnityEngine;
using Vortex.BattleSystem.ImpactRules.Abstractions;

namespace Vortex.BattleSystem.ImpactRules.Model.Runtime
{
    /// <summary>
    /// Внутреннее состояние основы: зарегистрированный список пешек поля. Писатель один — контроллер основы.
    /// Сбрасывается безусловно на старте сессии (в том числе вход в Play без перезагрузки домена), чтобы список
    /// прошлой сессии не держал уничтоженных пешек.
    /// </summary>
    internal static partial class BaseState
    {
        /// <summary>Зарегистрированный список пешек поля; null — не зарегистрирован</summary>
        internal static IPawnRoster Roster { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnSessionStart() => Roster = null;
    }
}
