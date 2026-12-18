using System;
using UnityEngine;
using Vortex.Core.NetworkSystem.Model;
using Vortex.Core.NetworkSystem.Model.Enums;
using Vortex.Core.ResourceSyncSystem.Model;
using Vortex.Core.ResourceSyncSystem.Model.Enums;
using Vortex.Core.ResourceSyncSystem.Providers;
using Vortex.Unity.EditorTools.Attributes;
using Vortex.Unity.NetworkSystem.Model;
using Vortex.Unity.ResourceSyncSystem.Model.Content;

namespace Vortex.Unity.ResourceSyncSystem.Providers
{
    /// <summary>
    /// Сериализуемая база провайдера в ассете настроек: ключ записи, режим автозапуска, цель запроса и объявленный
    /// вид содержимого. Выдаёт пакету запрос по цели, достроенный наследником, и требует от наследника вердикт
    /// по завершённому запросу.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Правила реализации — в <see cref="IResourceProvider"/>. Наследовать — только
    /// <see cref="ResourceProvider{TContent}"/>: вид содержимого задаётся типом. Конечный провайдер сам ставит
    /// <c>[Serializable]</c> (атрибут не наследуется — без него элемент не сохранится); переименование или перенос
    /// класса — через <c>[MovedFrom]</c>, иначе элемент ассета потеряет тип.
    /// </para>
    /// <para>
    /// Экземпляр живёт в ассете: рабочее состояние — не в сериализуемых полях. Имена полей <c>key</c>,
    /// <c>launchMode</c>, <c>target</c> — формат ассета, после релиза не менять. Значения здесь не проверяются —
    /// это делает проверка ассета пакета.
    /// </para>
    /// </remarks>
    [Serializable, ClassLabel("$EditorLabel")]
    public abstract class ResourceProvider : IResourceProvider
    {
        [SerializeField, Tooltip("Ключ записи кэша и адрес для запуска по запросу. Уникальный, непустой.")]
        private string key;

        [SerializeField, Tooltip("OnRequest — только по вызову Request. OnStartAndRequest — ещё и один раз " +
                                 "при старте приложения.")]
        private ResourceLaunchMode launchMode = ResourceLaunchMode.OnRequest;

        [SerializeField, Tooltip("Метод, хост из общего списка хостов и путь. Пустой путь — корень хоста.")]
        private QueryTarget target = new QueryTarget();

        /// <summary>Только для <see cref="ResourceProvider{TContent}"/>.</summary>
        internal ResourceProvider()
        {
        }

        /// <inheritdoc />
        public string Key => key;

        /// <inheritdoc />
        public ResourceLaunchMode LaunchMode => launchMode;

        /// <summary>
        /// Вид содержимого записи (наследник <see cref="ResourceContent"/>): по нему фильтрует выпадающий список
        /// ключей. Задаётся только <see cref="ResourceProvider{TContent}"/>.
        /// </summary>
        public abstract Type ContentKind { get; }

        /// <summary>
        /// Цель запроса — только для проверки ассета. Пустой путь допустим; неизвестное имя хоста — fast-fail ядра
        /// сети при отправке (для провайдера «при старте» — событие неудачи на первом запуске).
        /// </summary>
        internal QueryTarget Target => target;

        /// <summary>
        /// Запрос по цели (метод, хост, путь), достроенный <see cref="CreateQuery(Query, string)"/> наследника.
        /// </summary>
        Query IResourceProvider.CreateQuery(string data)
        {
            var query = target.CreateQuery();
            CreateQuery(query, data);
            return query;
        }

        /// <summary>
        /// Достройка запроса провайдером: параметры, тело, заголовки по аргументу запуска. Метод, хост и путь
        /// уже поставлены по цели.
        /// </summary>
        /// <remarks>
        /// Запрос нельзя отправлять, освобождать, переводить в автоосвобождение и снабжать обработчиками событий:
        /// отправкой, ожиданием и изъятием владеет пакет. Подменить запрос нельзя — пакет отправит этот.
        /// </remarks>
        /// <param name="query">Новый запрос в состоянии сборки.</param>
        /// <param name="data">Аргумент запуска; <c>null</c> — запуск при старте приложения.</param>
        protected abstract void CreateQuery(Query query, string data);

        /// <inheritdoc />
        public abstract ResourceParseResult Parse(Query completed, string data, string cached);

        /// <summary>
        /// Стандартный вердикт по итогу сети для <see cref="Parse"/>: <c>Success</c> — вердикт
        /// <paramref name="onSuccess"/> по телу; <c>NotModified</c> (304) — прежняя запись <paramref name="cached"/>,
        /// без неё — неудача; любой другой итог — неудача с его именем.
        /// </summary>
        /// <remarks>
        /// Удача и 304 — по итогу сети, не по коду: итог «превышен размер» приходит с кодом 2xx и обрезанным телом.
        /// Провайдер с другим правилом (например, 304 — отказ) пишет вердикт сам.
        /// </remarks>
        /// <param name="completed">Завершённый запрос.</param>
        /// <param name="cached">Текущая запись кэша; <c>null</c> — записи нет.</param>
        /// <param name="onSuccess">Вердикт по удачному запросу (тело, формат вида).</param>
        protected static ResourceParseResult ParseByOutcome(Query completed, string cached,
            Func<Query, ResourceParseResult> onSuccess)
        {
            switch (completed.Outcome.Value)
            {
                case QueryOutcome.Success:
                    return onSuccess(completed);
                case QueryOutcome.NotModified:
                    return cached != null
                        ? ResourceParseResult.Success(cached)
                        : ResourceParseResult.Failed("Ответ 304 без прежней записи.");
                default:
                    return ResourceParseResult.Failed($"Итог сети: {completed.Outcome.Value}.");
            }
        }

#if UNITY_EDITOR
        /// <summary>Подпись элемента в списке провайдеров инспектора: «тип: ключ».</summary>
        protected string EditorLabel => $"{GetType().Name}: {(string.IsNullOrEmpty(key) ? "[NOT SET]" : key)}";
#endif
    }

    /// <summary>
    /// База провайдера с видом содержимого <typeparamref name="TContent"/> — единственный путь наследования.
    /// </summary>
    /// <typeparam name="TContent">Вид содержимого записи (маркер).</typeparam>
    [Serializable]
    public abstract class ResourceProvider<TContent> : ResourceProvider where TContent : ResourceContent
    {
        /// <summary>Для конечных провайдеров.</summary>
        protected ResourceProvider()
        {
        }

        /// <inheritdoc />
        public sealed override Type ContentKind => typeof(TContent);
    }
}
