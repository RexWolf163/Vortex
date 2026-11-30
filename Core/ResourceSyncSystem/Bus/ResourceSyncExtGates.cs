#if USING_VORTEX_RESOURCE_SYNC
using System;
using System.Collections.Generic;
using Vortex.Core.LoggerSystem.Model;
using Valve = Vortex.Core.StateValve.StateValve;
using ValveMode = Vortex.Core.StateValve.ValveMode;

namespace Vortex.Core.ResourceSyncSystem.Bus
{
    /// <summary>
    /// Готовность пакета: клапан кэша (створки «глобальный сейв» и «пакет») и клапан сети (створка «сеть»),
    /// очередь <see cref="OnReady"/>.
    /// </summary>
    /// <remarks>
    /// Створки закрываются при создании шины, до любого чтения, и за запуск только открываются. Открывает их
    /// контроллер фиксации; подписки на готовность чужих систем ставит он же. Кэш читается и без сети.
    /// </remarks>
    public static partial class ResourceSync
    {
        private const string SaveGate = "GlobalSave";
        private const string PackageGate = "Package";
        private const string NetworkGate = "Network";

        private static readonly Valve CacheValve = new(ValveMode.And);
        private static readonly Valve NetworkValve = new(ValveMode.And);
        private static readonly List<Action> ReadyQueue = new();

        static ResourceSync()
        {
            CacheValve.Close(SaveGate);
            CacheValve.Close(PackageGate);
            NetworkValve.Close(NetworkGate);
            CacheValve.State.OnUpdate += OnCacheStateChanged;
        }

        /// <summary>Кэш готов: глобальный сейв загружен, ассет проверен, устаревшие записи удалены.</summary>
        internal static bool IsCacheReady => CacheValve.State.Value;

        /// <summary>Сеть готова к отправке: сетевое ядро получило драйвер и настройки.</summary>
        internal static bool IsNetworkReady => NetworkValve.State.Value;

        /// <summary>Открыть створку «глобальный сейв».</summary>
        internal static void OpenSaveGate() => CacheValve.Open(SaveGate);

        /// <summary>Открыть створку «пакет» (после чистки устаревших записей).</summary>
        internal static void OpenPackageGate() => CacheValve.Open(PackageGate);

        /// <summary>Открыть створку «сеть».</summary>
        internal static void OpenNetworkGate() => NetworkValve.Open(NetworkGate);

        private static void AddReady(Action handler)
        {
            if (handler == null)
                return;
            if (IsCacheReady)
                handler.Invoke();
            else
                ReadyQueue.Add(handler);
        }

        private static void RemoveReady(Action handler) => ReadyQueue.Remove(handler);

        // Кэш открылся: вызвать очередь по одному. Снятый за это время не вызывается; добавленный — уже вызван
        // сразу (клапан открыт). Каждый вызов изолирован: обработчики идут на стеке открывшего створку.
        private static void OnCacheStateChanged(bool isOpen)
        {
            if (!isOpen)
                return;

            while (ReadyQueue.Count > 0)
            {
                var handler = ReadyQueue[0];
                ReadyQueue.RemoveAt(0);
                try
                {
                    handler.Invoke();
                }
                catch (Exception exception)
                {
                    ResourceSyncTools.SafeLog(LogLevel.Error,
                        $"Исключение подписчика OnReady {handler.Method.DeclaringType?.Name}.{handler.Method.Name}: " +
                        $"{exception}", LogTag);
                }
            }
        }
    }
}
#endif
