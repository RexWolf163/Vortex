using System;
using System.Threading;
using Vortex.Core.LoggerSystem.Bus;
using Vortex.Core.LoggerSystem.Model;
using Vortex.Core.NetworkSystem.Model;
using Vortex.Core.NetworkSystem.Model.Body;
using Vortex.Core.NetworkSystem.Model.Enums;

namespace Vortex.Core.NetworkSystem.Controllers
{
    /// <summary>
    /// Сборка запроса цепочкой: каждая операция пишет в <see cref="Query"/> одно значение или обработчик
    /// и возвращает тот же запрос.
    /// </summary>
    /// <remarks>
    /// Операции допустимы, только пока запрос собирается (<see cref="QueryState.Building"/>). Вызов на запущенном
    /// запросе — ошибка программиста: исключение. Значения здесь не проверяются — их проверяет запуск запроса.
    /// </remarks>
    public static class QueryController
    {
        #region Адрес

        /// <summary>Основа адреса — имя хоста из настроек связи. Заданный ранее полный URL сбрасывается.</summary>
        public static Query SetHost(this Query query, string hostName)
        {
            RequireBuilding(query, nameof(SetHost));
            query.Url.HostName = hostName;
            query.Url.FullUrl = null;
            return query;
        }

        /// <summary>Основа адреса — полный URL. Заданное ранее имя хоста сбрасывается.</summary>
        public static Query SetUrl(this Query query, string fullUrl)
        {
            RequireBuilding(query, nameof(SetUrl));
            query.Url.FullUrl = fullUrl;
            query.Url.HostName = null;
            return query;
        }

        /// <summary>Путь относительно основы. Берётся как есть: экранирует тот, кто его задаёт.</summary>
        public static Query SetPath(this Query query, string path)
        {
            RequireBuilding(query, nameof(SetPath));
            query.Url.Path = path;
            return query;
        }

        /// <summary>
        /// Параметр адреса. Повтор имени (с учётом регистра) заменяет значение на прежнем месте,
        /// в лог пишется предупреждение.
        /// </summary>
        public static Query SetParameter(this Query query, string name, object value)
        {
            RequireBuilding(query, nameof(SetParameter));
            var url = query.Url;
            var index = IndexOfParameter(url, name);
            if (index < 0)
            {
                url.AddParameter(name, value);
                return query;
            }

            Log.Print(LogLevel.Warning,
                $"Запрос №{query.Id}: параметр «{name}» задан повторно — значение заменено.",
                nameof(QueryController));
            url.SetParameter(index, value);
            return query;
        }

        #endregion

        #region Тело и заголовки

        /// <summary>Тело запроса. <c>null</c> — тела нет.</summary>
        public static Query SetBody(this Query query, QueryBody body)
        {
            RequireBuilding(query, nameof(SetBody));
            query.Body = body;
            return query;
        }

        /// <summary>
        /// Дополнительный заголовок. Повтор имени (без учёта регистра) заменяет значение. Несколько значений
        /// одного заголовка передаются одной строкой через запятую.
        /// </summary>
        public static Query SetHeader(this Query query, string name, string value)
        {
            RequireBuilding(query, nameof(SetHeader));
            query.WriteHeader(name, value);
            return query;
        }

        #endregion

        #region Выполнение

        /// <summary>Таймаут попытки, секунды. Не задан — берётся из настроек связи.</summary>
        public static Query SetTimeout(this Query query, float seconds)
        {
            RequireBuilding(query, nameof(SetTimeout));
            query.Timeout = seconds;
            return query;
        }

        /// <summary>Разрешить или запретить повторы. Не задано — по методу: GET — да, остальные — нет.</summary>
        public static Query SetRetry(this Query query, bool allow)
        {
            RequireBuilding(query, nameof(SetRetry));
            query.AllowRetry = allow;
            return query;
        }

        /// <summary>
        /// Политика повторов запроса — заменяет прежнюю. <c>null</c> — политика из настроек связи.
        /// Новую политику собирают из имеющейся её методами замены значений.
        /// </summary>
        public static Query SetRetryPolicy(this Query query, RetryPolicy policy)
        {
            RequireBuilding(query, nameof(SetRetryPolicy));
            query.RetryPolicy = policy;
            return query;
        }

        /// <summary>Автоосвобождение: запрос покидает реестр сам по завершении.</summary>
        public static Query SetAutoRelease(this Query query, bool autoRelease)
        {
            RequireBuilding(query, nameof(SetAutoRelease));
            query.AutoRelease = autoRelease;
            return query;
        }

        /// <summary>Внешний токен отмены.</summary>
        public static Query SetToken(this Query query, CancellationToken token)
        {
            RequireBuilding(query, nameof(SetToken));
            query.CancellationToken = token;
            return query;
        }

        /// <summary>Сохранить ответ в файл по этому пути. <c>null</c> — ответ в память.</summary>
        public static Query SetResponseFile(this Query query, string filePath)
        {
            RequireBuilding(query, nameof(SetResponseFile));
            query.ResponseFilePath = filePath;
            return query;
        }

        #endregion

        #region Обработчики

        /// <summary>Обработчик смены состояния — заменяет прежний. <c>null</c> — обработчика нет.</summary>
        public static Query OnState(this Query query, Action<Query> handler)
        {
            RequireBuilding(query, nameof(OnState));
            query.StateHandler = handler;
            return query;
        }

        /// <summary>Обработчик присвоения итога — заменяет прежний. <c>null</c> — обработчика нет.</summary>
        public static Query OnOutcome(this Query query, Action<Query> handler)
        {
            RequireBuilding(query, nameof(OnOutcome));
            query.OutcomeHandler = handler;
            return query;
        }

        /// <summary>Обработчик изменения прогресса отправки — заменяет прежний. <c>null</c> — обработчика нет.</summary>
        public static Query OnUploadProgress(this Query query, Action<Query> handler)
        {
            RequireBuilding(query, nameof(OnUploadProgress));
            query.UploadProgressHandler = handler;
            return query;
        }

        /// <summary>Обработчик изменения прогресса скачивания — заменяет прежний. <c>null</c> — обработчика нет.</summary>
        public static Query OnDownloadProgress(this Query query, Action<Query> handler)
        {
            RequireBuilding(query, nameof(OnDownloadProgress));
            query.DownloadProgressHandler = handler;
            return query;
        }

        #endregion

        /// <summary>
        /// Страж цепочки: запрос ещё собирается, иначе fast-fail. Общий для основных операций и коротких форм.
        /// </summary>
        /// <param name="query">Запрос, над которым вызвана операция.</param>
        /// <param name="operation">Имя операции для сообщения об ошибке.</param>
        internal static void RequireBuilding(Query query, string operation)
        {
            if (query.State.Value == QueryState.Building)
                return;
            throw NetworkTools.Fail(new InvalidOperationException(
                    $"Запрос №{query.Id}: {operation} вызван после запуска (состояние {query.State.Value}). " +
                    "Запрос собирается только до запуска; для повтора нужен новый запрос."),
                nameof(QueryController));
        }

        /// <summary>Место параметра с таким именем (с учётом регистра) в списке или <c>-1</c>.</summary>
        private static int IndexOfParameter(UrlData url, string name)
        {
            var parameters = url.Parameters;
            for (var i = 0; i < parameters.Count; i++)
                if (string.Equals(parameters[i].Key, name, StringComparison.Ordinal))
                    return i;
            return -1;
        }
    }
}
