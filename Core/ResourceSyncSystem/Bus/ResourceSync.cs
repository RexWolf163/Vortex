using System;
using Cysharp.Threading.Tasks;
using Vortex.Core.LoggerSystem.Model;
using Vortex.Core.ResourceSyncSystem.Model;
#if USING_VORTEX_RESOURCE_SYNC
using Vortex.Core.ResourceSyncSystem.Controllers;
using Vortex.Core.SaveSystem.Bus;
#endif

namespace Vortex.Core.ResourceSyncSystem.Bus
{
    /// <summary>
    /// Публичная точка входа потребителей пакета обновления ресурсов: запуск провайдера по ключу, чтение записи
    /// кэша, отложенная подписка на готовность кэша и общее событие итога запуска.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Шина есть всегда. При выключенном пакете: <see cref="TryGet"/> — записи нет, <see cref="OnReady"/>
    /// выполняется сразу (как пустой клапан), <see cref="Request"/> — событие неудачи «пакет выключен».
    /// </para>
    /// <para>
    /// Контракт потребителя: в <see cref="OnReady"/> прочитать кэш (<see cref="TryGet"/>), затем подписаться на
    /// <see cref="OnResult"/>. Чтение до готовности — ошибка потребителя. Если самозапуск пакета не прошёл
    /// (ошибка ассета настроек), <see cref="OnReady"/> не наступит никогда.
    /// </para>
    /// </remarks>
    public static partial class ResourceSync
    {
        private const string LogTag = nameof(ResourceSync);

        /// <summary>Текст неудачи запуска при выключенном пакете.</summary>
        internal const string DisabledError = "Пакет обновления ресурсов выключен.";

        /// <summary>
        /// Одно общее событие итога запуска любого провайдера; потребитель фильтрует по ключу. Исключение
        /// подписчика логируется и не мешает остальным.
        /// </summary>
        public static event Action<ResourceResult> OnResult;

        /// <summary>
        /// Отложенная подписка на готовность кэша: до готовности обработчик ставится в очередь (вызывается один
        /// раз), после — выполняется сразу. При выключенном пакете — сразу.
        /// </summary>
        public static event Action OnReady
        {
            add
            {
#if USING_VORTEX_RESOURCE_SYNC
                AddReady(value);
#else
                value?.Invoke();
#endif
            }
            remove
            {
#if USING_VORTEX_RESOURCE_SYNC
                RemoveReady(value);
#endif
            }
        }

        /// <summary>
        /// Есть ли запись кэша по ключу. Значение <c>null</c> из сохранения — записи нет; пустая строка — запись
        /// есть (последний удачный результат). При выключенном пакете — <c>false</c>.
        /// </summary>
        /// <param name="key">Ключ провайдера; <c>null</c> — fast-fail.</param>
        /// <param name="value">Строка записи; при <c>false</c> — <c>null</c>.</param>
        public static bool TryGet(string key, out string value)
        {
            if (key == null)
                throw ResourceSyncTools.Fail(new ArgumentNullException(nameof(key), "Ключ записи кэша — null."),
                    LogTag);
#if USING_VORTEX_RESOURCE_SYNC
            return GlobalSaveController.Get<ResourceCacheData>().TryRead(key, out value);
#else
            value = null;
            return false;
#endif
        }

        /// <summary>
        /// Запустить провайдер по ключу. Итог — ровно одно событие <see cref="OnResult"/>, всегда после возврата
        /// из вызова. Неизвестный ключ и вызов до инициализации пакета (самозапуск не прошёл) — исключение
        /// вызывающему, без события. При выключенном пакете — событие неудачи «пакет выключен».
        /// </summary>
        /// <param name="key">Ключ провайдера; <c>null</c> или пустой — fast-fail.</param>
        /// <param name="data">Аргумент запуска для провайдера.</param>
        public static void Request(string key, string data)
        {
            if (key == null)
                throw ResourceSyncTools.Fail(new ArgumentNullException(nameof(key), "Ключ провайдера — null."),
                    LogTag);
            if (key.Length == 0)
                throw ResourceSyncTools.Fail(new ArgumentException("Ключ провайдера пуст.", nameof(key)), LogTag);
#if USING_VORTEX_RESOURCE_SYNC
            ResourceSyncController.Request(key, data);
#else
            RaiseResultDeferred(ResourceResult.NotSent(key, data, DisabledError)).Forget();
#endif
        }

        /// <summary>Поднять событие итога: каждый подписчик изолирован, его исключение логируется.</summary>
        internal static void RaiseResult(ResourceResult result)
        {
            var handlers = OnResult;
            if (handlers == null)
                return;

            foreach (var handler in handlers.GetInvocationList())
            {
                try
                {
                    ((Action<ResourceResult>)handler).Invoke(result);
                }
                catch (Exception exception)
                {
                    ResourceSyncTools.SafeLog(LogLevel.Error,
                        $"Исключение подписчика OnResult {handler.Method.DeclaringType?.Name}.{handler.Method.Name} " +
                        $"(ключ «{result.Key}»): {exception}", LogTag);
                }
            }
        }

        /// <summary>Поднять событие итога после возврата из вызова запуска — на следующем шаге цикла.</summary>
        internal static async UniTaskVoid RaiseResultDeferred(ResourceResult result)
        {
            await UniTask.Yield();
            RaiseResult(result);
        }
    }
}
