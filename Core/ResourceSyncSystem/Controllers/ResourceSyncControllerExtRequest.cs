#if USING_VORTEX_RESOURCE_SYNC
using System;
using System.Diagnostics;
using System.Xml;
using Cysharp.Threading.Tasks;
using Vortex.Core.NetworkSystem.Controllers;
using Vortex.Core.NetworkSystem.Model;
using Vortex.Core.NetworkSystem.Model.Enums;
using Vortex.Core.ResourceSyncSystem.Bus;
using Vortex.Core.ResourceSyncSystem.Model;
using Vortex.Core.ResourceSyncSystem.Providers;
using Vortex.Core.SaveSystem.Bus;

namespace Vortex.Core.ResourceSyncSystem.Controllers
{
    /// <summary>
    /// Один запуск провайдера: ранние отказы — отложенной выдачей; запрос по цели и достройка провайдера,
    /// отправка, ожидание, изъятие, разбор, приведение переводов строк, предел, проверка символов, запись
    /// и фиксация, событие итога.
    /// </summary>
    internal static partial class ResourceSyncController
    {
        private static void Start(IResourceProvider provider, string data)
        {
            var key = provider.Key;
            if (!ResourceSync.IsCacheReady)
            {
                Defer(ResourceResult.NotSent(key, data, CacheNotReady));
                return;
            }

            if (!ResourceSync.IsNetworkReady)
            {
                Defer(ResourceResult.NotSent(key, data, NetworkNotReady));
                return;
            }

            Query query;
            try
            {
                query = provider.CreateQuery(data);
            }
            catch (Exception exception)
            {
                LogError(exception);
                Defer(ResourceResult.NotSent(key, data, StepError("сборка запроса", exception)));
                return;
            }

            if (query == null || query.AutoRelease || query.State.Value != QueryState.Building)
            {
                LogError(key, ContractError);
                // Запрос, уже запущенный провайдером без автоосвобождения, иначе остался бы в реестре сети до выхода
                if (query != null && !query.AutoRelease && query.State.Value != QueryState.Building)
                    ReleaseSafe(query);
                Defer(ResourceResult.NotSent(key, data, ContractError));
                return;
            }

            try
            {
                query.Send();
            }
            catch (Exception exception)
            {
                LogError(exception);
                Defer(ResourceResult.NotSent(key, data, StepError("отправка", exception)));
                return;
            }

            Run(provider, data, query, Stopwatch.StartNew()).Forget();
        }

        private static async UniTaskVoid Run(IResourceProvider provider, string data, Query query, Stopwatch watch)
        {
            // Запрос, завершённый уже внутри отправки (выход из приложения из обработчика запуска), — кадр ожидания,
            // чтобы итог не пришёл внутри вызова. Иначе продолжение — со стека завершения сети, в том числе при
            // выходе: событие «отменён» доходит в том же кадре.
            var state = query.State.Value;
            if (state == QueryState.Completed || state == QueryState.Released)
                await UniTask.Yield();

            ResourceResult result;
            var isTaken = false;
            try
            {
                await query.WaitAsync();
                query.GetResult();
                isTaken = true;
                result = Complete(provider, data, query);
            }
            catch (Exception exception)
            {
                if (!isTaken)
                    ReleaseSafe(query);
                result = ResourceResult.Failed(provider.Key, data, query,
                    StepError(isTaken ? "разбор" : "ожидание", exception));
                LogError(exception);
            }

            LogResult(result, watch.Elapsed.TotalMilliseconds);
            ResourceSync.RaiseResult(result);
        }

        private static ResourceResult Complete(IResourceProvider provider, string data, Query query)
        {
            var key = provider.Key;
            var cache = Cache;
            cache.TryRead(key, out var cached);

            var parsed = provider.Parse(query, data, cached)
                         ?? throw new InvalidOperationException("Parse вернул null.");
            if (parsed.Error != null)
                return ResourceResult.Failed(key, data, query, parsed.Error);

            var value = NormalizeNewLines(parsed.Value);
            if (_maxEntryLength > 0 && value.Length > _maxEntryLength)
            {
                var error = LimitError(value.Length);
                LogError(key, error);
                return ResourceResult.Failed(key, data, query, error);
            }

            if (!IsXmlSafe(value))
            {
                LogError(key, XmlError);
                return ResourceResult.Failed(key, data, query, XmlError);
            }

            if (!string.Equals(value, cached, StringComparison.Ordinal))
            {
                cache.Write(key, value);
                CommitSafe();
            }

            return ResourceResult.Success(key, data, query, value);
        }

        private static void Defer(ResourceResult result)
        {
            LogResult(result, 0d);
            ResourceSync.RaiseResultDeferred(result).Forget();
        }

        // Фиксация модуля кэша (запуск и чистка): запись в памяти — уже итог (I1); исключение фиксации (чужой
        // подписчик изменений сейва — файл к этому моменту записан) пишется в лог и следующий шаг не срывает.
        private static void CommitSafe()
        {
            try
            {
                GlobalSaveController.Commit<ResourceCacheData>();
            }
            catch (Exception exception)
            {
                LogError(exception);
            }
        }

        private static void ReleaseSafe(Query query)
        {
            try
            {
                query.Release();
            }
            catch (Exception exception)
            {
                LogError(exception);
            }
        }

        // XML-контейнер глобального сейва при чтении сводит «\r\n» и «\r» к «\n»: без приведения строка с «\r»
        // в следующем запуске не совпала бы с записью кэша — лишняя перезапись и другая основа для склейки.
        private static string NormalizeNewLines(string value) =>
            value.IndexOf('\r') < 0 ? value : value.Replace("\r\n", "\n").Replace('\r', '\n');

        // Строка пишется в XML-контейнер глобального сейва: недопустимый в XML 1.0 символ сорвал бы запись сейва.
        private static bool IsXmlSafe(string value)
        {
            if (value.Length == 0)
                return true;
            try
            {
                XmlConvert.VerifyXmlChars(value);
                return true;
            }
            catch (XmlException)
            {
                return false;
            }
        }
    }
}
#endif
