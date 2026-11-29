using System;
using System.Collections.Generic;
using System.Threading;
using Vortex.Core.Extensions.LogicExtensions.Actions;
using Vortex.Core.Extensions.ReactiveValues;
using Vortex.Core.NetworkSystem.Model.Body;
using Vortex.Core.NetworkSystem.Model.Enums;

namespace Vortex.Core.NetworkSystem.Model
{
    /// <summary>
    /// Один HTTP-запрос от сборки до момента, когда его забрали: номер, параметры, заданные до запуска,
    /// обработчики, наблюдаемые состояние, итог и прогресс, номер текущей попытки, ответ.
    /// </summary>
    /// <remarks>
    /// Модель пассивна: параметры задаёт сборка запроса до запуска, наблюдаемые поля и ход выполнения ведёт
    /// контроллер. Значение «не задано» (<c>null</c>) остаётся в запросе и после запуска: действующее значение
    /// контроллер берёт из настроек связи и в запрос не пишет.
    /// </remarks>
    public sealed class Query
    {
        private readonly Dictionary<string, string> _headers = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>Номер запроса: последовательный в рамках сессии.</summary>
        public int Id { get; }

        #region Параметры

        /// <summary>
        /// HTTP-метод. Его всегда задаёт точка входа пакета при создании запроса: начальное значение
        /// не используется.
        /// </summary>
        public QueryMethod Method { get; internal set; }

        /// <summary>Адрес: основа, путь, параметры.</summary>
        public UrlData Url { get; }

        /// <summary>Тело. <c>null</c> — тела нет.</summary>
        public QueryBody Body { get; internal set; }

        /// <summary>Дополнительные заголовки; имена — без учёта регистра.</summary>
        public IReadOnlyDictionary<string, string> Headers => _headers;

        /// <summary>Таймаут попытки, секунды. <c>null</c> — из настроек связи.</summary>
        public float? Timeout { get; internal set; }

        /// <summary>Разрешены ли повторы. <c>null</c> — по методу: GET — да, остальные — нет.</summary>
        public bool? AllowRetry { get; internal set; }

        /// <summary>Политика повторов. <c>null</c> — из настроек связи.</summary>
        public RetryPolicy RetryPolicy { get; internal set; }

        /// <summary>Автоосвобождение: запрос покидает реестр сам по завершении.</summary>
        public bool AutoRelease { get; internal set; }

        /// <summary>Внешний токен отмены.</summary>
        public CancellationToken CancellationToken { get; internal set; }

        /// <summary>Путь к файлу-приёмнику ответа. <c>null</c> — ответ в память.</summary>
        public string ResponseFilePath { get; internal set; }

        #endregion

        #region Обработчики

        /// <summary>
        /// Обработчик смены состояния. <c>null</c> — обработчика нет. На событие один обработчик: повторное
        /// задание заменяет прежний. Вызывает только контроллер, сразу после смены состояния.
        /// </summary>
        internal Action<Query> StateHandler { get; set; }

        /// <summary>
        /// Обработчик присвоения итога. <c>null</c> — обработчика нет. На событие один обработчик: повторное
        /// задание заменяет прежний. Вызывает только контроллер, сразу после присвоения итога.
        /// </summary>
        internal Action<Query> OutcomeHandler { get; set; }

        /// <summary>
        /// Обработчик изменения прогресса отправки. <c>null</c> — обработчика нет. На событие один обработчик: повторное
        /// задание заменяет прежний. Вызывает только контроллер, сразу после изменения прогресса отправки.
        /// </summary>
        internal Action<Query> UploadProgressHandler { get; set; }

        /// <summary>
        /// Обработчик изменения прогресса скачивания. <c>null</c> — обработчика нет. На событие один обработчик: повторное
        /// задание заменяет прежний. Вызывает только контроллер, сразу после изменения прогресса скачивания.
        /// </summary>
        internal Action<Query> DownloadProgressHandler { get; set; }

        #endregion

        #region Наблюдаемые

        /// <summary>Состояние. Меняет только владелец замка.</summary>
        public EnumData<QueryState> State { get; } = new(QueryState.Building);

        /// <summary>Итог. До завершения — <see cref="QueryOutcome.None"/>. Меняет только владелец замка.</summary>
        public EnumData<QueryOutcome> Outcome { get; } = new(QueryOutcome.None);

        /// <summary>Прогресс отправки, 0…1. Меняет только владелец замка.</summary>
        public FloatData UploadProgress { get; } = new(0f);

        /// <summary>Прогресс скачивания, 0…1. Меняет только владелец замка.</summary>
        public FloatData DownloadProgress { get; } = new(0f);

        #endregion

        #region Ход выполнения

        /// <summary>Номер текущей попытки. <c>0</c> — попыток ещё не было.</summary>
        public int Attempt { get; internal set; }

        /// <summary>Ответ. До завершения — <c>null</c>.</summary>
        public Result Result { get; internal set; }

        #endregion

        /// <summary>Создать запрос в состоянии <see cref="QueryState.Building"/> с пустым адресом.</summary>
        /// <param name="id">Номер запроса.</param>
        internal Query(int id)
        {
            Id = id;
            Url = new UrlData();
        }

        /// <summary>
        /// Запереть наблюдаемые поля ключом владельца. Зовёт контроллер при создании запроса; ключ в запросе
        /// не хранится.
        /// </summary>
        internal void SetOwner(object key)
        {
            State.SetOwner(key);
            Outcome.SetOwner(key);
            UploadProgress.SetOwner(key);
            DownloadProgress.SetOwner(key);
        }

        /// <summary>Записать заголовок. Заголовок с тем же именем заменяется.</summary>
        internal void WriteHeader(string name, string value) => _headers[name] = value;

        /// <summary>Вызвать обработчик состояния. Зовёт контроллер после смены состояния.</summary>
        internal void CallStateHandler() => StateHandler.Fire(this);

        /// <summary>Вызвать обработчик итога. Зовёт контроллер после присвоения итога.</summary>
        internal void CallOutcomeHandler() => OutcomeHandler.Fire(this);

        /// <summary>Вызвать обработчик прогресса отправки. Зовёт контроллер после изменения прогресса.</summary>
        internal void CallUploadProgressHandler() => UploadProgressHandler.Fire(this);

        /// <summary>Вызвать обработчик прогресса скачивания. Зовёт контроллер после изменения прогресса.</summary>
        internal void CallDownloadProgressHandler() => DownloadProgressHandler.Fire(this);
    }
}
