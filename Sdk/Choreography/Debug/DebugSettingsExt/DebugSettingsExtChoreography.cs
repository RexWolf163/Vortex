using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Unity.EditorTools.Attributes;

namespace Vortex.Unity.DebugSystem
{
    /// <summary>
    /// Partial-расширение <see cref="DebugSettings"/> от пакета Choreography.
    /// Подключается к сборке <c>ru.vortex.unity.debug</c> через <c>ru.vortex.unity.debug.asmref</c>.
    /// Добавляет переключатель метрик синхронизации хореографии; учитывается только при включённом общем
    /// <c>DebugMode</c>.
    /// </summary>
    public partial class DebugSettings
    {
        [BoxGroup("Log Settings")] [SerializeField] [ToggleButton(isSingleButton: true)]
        [Tooltip("Метрики синхронизации хореографии: по каждой завершённой точке — запись в лог с ключом хореографа " +
                 "(лидер, рассинхрон, клапан).")]
        private bool choreographyMetrics;

        /// <summary>
        /// Метрики синхронизации хореографии. <c>true</c>, только если включены и общий <c>DebugMode</c>,
        /// и переключатель пакета.
        /// </summary>
        public bool ChoreographyDebugMode => DebugMode && choreographyMetrics;
    }
}
