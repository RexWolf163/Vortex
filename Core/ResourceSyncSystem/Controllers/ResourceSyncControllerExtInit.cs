#if USING_VORTEX_RESOURCE_SYNC
using System;
using Vortex.Core.NetworkSystem.Bus;
using Vortex.Core.ResourceSyncSystem.Bus;
using Vortex.Core.ResourceSyncSystem.Model;
using Vortex.Core.SaveSystem.Bus;

namespace Vortex.Core.ResourceSyncSystem.Controllers
{
    /// <summary>
    /// Инициализация контроллера фиксации: подписки на готовность глобального сейва и сети, чистка устаревших
    /// записей, старт провайдеров «при старте» (ровно один раз за запуск).
    /// </summary>
    internal static partial class ResourceSyncController
    {
        /// <summary>Модуль кэша текущего глобального сохранения.</summary>
        private static ResourceCacheData Cache => GlobalSaveController.Get<ResourceCacheData>();

        private static void Subscribe()
        {
            GlobalSaveController.OnInit -= OnSaveInit;
            GlobalSaveController.OnInit += OnSaveInit;
            Network.OnInit -= OnNetworkInit;
            Network.OnInit += OnNetworkInit;
        }

        // На стеке рассылки готовности сейва: она подписчиков не изолирует — своё исключение пишем в лог. Фиксация
        // чистки — изолированно: её сбой не срывает открытие створки «пакет» и старт.
        private static void OnSaveInit()
        {
            try
            {
                ResourceSync.OpenSaveGate();
                var removed = Cache.RemoveUnknown(_providers);
                if (removed > 0)
                    CommitSafe();
                LogCleanup(removed);
                ResourceSync.OpenPackageGate();
                TryStartup();
            }
            catch (Exception exception)
            {
                LogError(exception);
            }
        }

        // Готовность сети — по её контракту: Network.OnInit наступает только после проверки и приёма настроек
        // драйвера (настройки битые — сеть готовность не объявляет, створка не открывается). На стеке рассылки
        // готовности сети: она подписчиков не изолирует — своё исключение пишем в лог.
        private static void OnNetworkInit()
        {
            try
            {
                ResourceSync.OpenNetworkGate();
                TryStartup();
            }
            catch (Exception exception)
            {
                LogError(exception);
            }
        }

        private static void TryStartup()
        {
            if (_isStartDone || !ResourceSync.IsCacheReady || !ResourceSync.IsNetworkReady)
                return;
            _isStartDone = true;

            foreach (var provider in _startup)
            {
                try
                {
                    Start(provider, null);
                }
                catch (Exception exception)
                {
                    LogError(exception);
                }
            }
        }
    }
}
#endif
