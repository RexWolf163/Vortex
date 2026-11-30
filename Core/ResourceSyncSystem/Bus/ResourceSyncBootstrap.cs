#if USING_VORTEX_RESOURCE_SYNC
using System.Collections.Generic;
using Vortex.Core.ResourceSyncSystem.Controllers;
using Vortex.Core.ResourceSyncSystem.Providers;

namespace Vortex.Core.ResourceSyncSystem.Bus
{
    /// <summary>
    /// Публичный вход самозапуска Unity-слоя в ядро пакета: передать контроллеру фиксации провайдеров и предел
    /// длины записи. Вызывает только самозапуск Unity-слоя, один раз за запуск — повтор fast-fail.
    /// </summary>
    public static class ResourceSyncBootstrap
    {
        /// <summary>Передать проверенные провайдеры ассета и предел длины записи в символах (0 — без предела).</summary>
        public static void Initialize(IReadOnlyList<IResourceProvider> providers, int maxEntryLength) =>
            ResourceSyncController.Initialize(providers, maxEntryLength);
    }
}
#endif
