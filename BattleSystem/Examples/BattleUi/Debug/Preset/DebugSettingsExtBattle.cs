using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Unity.EditorTools.Attributes;

namespace Vortex.Unity.DebugSystem
{
    public partial class DebugSettings
    {
        /// <summary>
        /// Лог-диагностика боя в консоль: ход, применение способностей, урон, мана за ход, решения ИИ
        /// </summary>
        [BoxGroup("Log Settings")]
        [SerializeField] [ToggleButton(isSingleButton: true)] private bool battleLogs;

        /// <summary>
        /// Пропущенные (Ignore) пункты журнала боя — в лог-диагностику боя. Доступен при включённом Battle Logs
        /// </summary>
        [BoxGroup("Log Settings")]
        [SerializeField, ShowIf(nameof(battleLogs))] [ToggleButton(isSingleButton: true)]
        private bool battleLogIgnored;

        public bool BattleDebugMode => DebugMode && battleLogs;

        public bool BattleLogIgnoredDebugMode => BattleDebugMode && battleLogIgnored;
    }
}
