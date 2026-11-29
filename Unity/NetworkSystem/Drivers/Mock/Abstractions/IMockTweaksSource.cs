#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using Vortex.Unity.NetworkSystem.Drivers.Mock.Config;
using Vortex.Unity.NetworkSystem.Drivers.Mock.Model;

namespace Vortex.Unity.NetworkSystem.Drivers.Mock.Abstractions
{
    /// <summary>
    /// То, что подключённый драйвер мока отдаёт панели для записи подкрутки: сама подкрутка и правила
    /// текущей инициализации, по которым проверяется идентификатор правила.
    /// </summary>
    /// <remarks>
    /// Команд здесь нет: подкрутку меняют операции контроллера подкрутки. Пока источник подключён
    /// к шине мока, оба значения заданы.
    /// </remarks>
    internal interface IMockTweaksSource
    {
        /// <summary>Подкрутка подключённого мока.</summary>
        MockTweaks Tweaks { get; }

        /// <summary>Правила текущей инициализации мока.</summary>
        IReadOnlyList<MockRule> Rules { get; }
    }
}
#endif
