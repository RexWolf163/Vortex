#if USING_VORTEX_RESOURCE_SYNC
using System;
using Vortex.Core.LoggerSystem.Model;
using Vortex.Core.ResourceSyncSystem.Model;
using Vortex.Core.SettingsSystem.Bus;

namespace Vortex.Core.ResourceSyncSystem.Controllers
{
    /// <summary>
    /// Тексты неудач и лог контроллера фиксации. Подробный лог — по тумблеру <c>ResourceSyncDebugMode</c>;
    /// ошибки (исключения, предел, недопустимые символы, нарушение контракта) пишутся всегда. Содержимое значения
    /// не пишется. Сбой записи лога ход запуска не прерывает.
    /// </summary>
    internal static partial class ResourceSyncController
    {
        private const string CacheNotReady = "Кэш не готов.";
        private const string NetworkNotReady = "Сеть не готова.";

        private const string ContractError =
            "Провайдер вернул запрос, который пакет не может отправить (null, автоосвобождение или уже запущен).";

        private const string XmlError = "Строка содержит символы, недопустимые в сохранении.";

        private static string LimitError(int length) =>
            $"Строка {length} символов длиннее предела {_maxEntryLength}.";

        // Сообщение исключения не пишется в текст итога: в нём может оказаться содержимое ответа.
        private static string StepError(string step, Exception exception) =>
            $"Исключение на шаге «{step}»: {exception.GetType().Name}.";

        private static bool IsVerbose => Settings.Data()?.ResourceSyncDebugMode ?? false;

        // Единственный путь записи в лог контроллера — безопасный лог пакета: сбой самого лога не срывает выдачу
        // итога или чужую очередь готовности.
        private static void Print(LogLevel level, string text) => ResourceSyncTools.SafeLog(level, text, LogTag);

        private static void LogError(Exception exception) => Print(LogLevel.Error, exception.ToString());

        private static void LogError(string key, string text) => Print(LogLevel.Error, $"«{key}»: {text}");

        private static void LogResult(ResourceResult result, double milliseconds)
        {
            try
            {
                if (!IsVerbose)
                    return;
                var query = result.Query;
                var outcome = query == null ? "не отправлен" : query.Outcome.Value.ToString();
                var code = query?.Result == null ? "-" : query.Result.StatusCode.ToString();
                var length = result.Value == null ? "-" : result.Value.Length.ToString();
                Print(LogLevel.Common,
                    $"[ResourceSync] «{result.Key}» data=«{result.Data}»: {outcome}, код {code}, длина {length}, " +
                    $"ошибка «{result.Error}», {milliseconds:0} мс");
            }
            catch
            {
                // Тумблер или формат недоступны — подробная строка пропускается
            }
        }

        private static void LogCleanup(int removed)
        {
            try
            {
                if (IsVerbose)
                    Print(LogLevel.Common, $"[ResourceSync] Удалено записей без провайдера: {removed}.");
            }
            catch
            {
                // Тумблер недоступен — подробная строка пропускается
            }
        }
    }
}
#endif
