using UnityEngine;
using Vortex.BattleSystem.ImpactRules.Settings;

namespace Vortex.BattleSystem.ImpactRules.Model.Runtime
{
    internal static partial class BaseState
    {
        /// <summary>Загруженный ассет настроек основы; null — ещё не загружен</summary>
        internal static BattleSystemImpactRulesSettings Settings { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSettingsOnSessionStart() => Settings = null;
    }
}
