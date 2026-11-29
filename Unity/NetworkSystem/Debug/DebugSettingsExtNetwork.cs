using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Unity.EditorTools.Attributes;

namespace Vortex.Unity.DebugSystem
{
    /// <summary>
    /// Partial-расширение <see cref="DebugSettings"/> от пакета NetworkSystem.
    /// Подключается к сборке <c>ru.vortex.unity.debug</c> через <c>ru.vortex.unity.debug.asmref</c>.
    /// Добавляет переключатель подробных логов сети; учитывается только при включённом общем <c>DebugMode</c>.
    /// </summary>
    public partial class DebugSettings
    {
        [BoxGroup("Log Settings")] [SerializeField] [ToggleButton(isSingleButton: true)]
        private bool networkLogs;

        /// <summary>
        /// Подробные логи сети (ход запросов). <c>true</c>, только если включены и общий <c>DebugMode</c>,
        /// и переключатель пакета. Ошибки и предупреждения пишутся всегда.
        /// </summary>
        public bool NetworkDebugMode => DebugMode && networkLogs;
    }
}
