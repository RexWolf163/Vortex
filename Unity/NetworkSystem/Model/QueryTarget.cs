using System;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Core.NetworkSystem.Bus;
using Vortex.Core.NetworkSystem.Controllers;
using Vortex.Core.NetworkSystem.Model;
using Vortex.Core.NetworkSystem.Model.Enums;
using Vortex.Unity.NetworkSystem.Attributes;

namespace Vortex.Unity.NetworkSystem.Model
{
    /// <summary>
    /// Куда и каким методом обращается запрос — сериализуемое поле хэндлера: HTTP-метод, имя хоста из настроек
    /// связи и путь относительно хоста. Схема, адрес и порт берутся из активного окружения по имени хоста,
    /// поэтому здесь их нет; параметры, тело и прочее задаются в цепочке созданного запроса.
    /// </summary>
    /// <remarks>
    /// Только данные и создание запроса. Значения не проверяются: неизвестное имя хоста и неверный путь —
    /// fast-fail ядра при запуске запроса (<c>Send</c>).
    /// </remarks>
    [Serializable, HideReferenceObjectPicker]
    public sealed class QueryTarget
    {
        [SerializeField, Tooltip("HTTP-метод запроса.")]
        private QueryMethod method = QueryMethod.Get;

        [SerializeField, HostField, Tooltip("Имя хоста из общего списка хостов настроек связи. " +
                                            "Адрес (схема, хост, порт) — из активного окружения.")]
        private string host;

        [SerializeField, Tooltip("Путь относительно адреса хоста, без параметров. Берётся как есть: " +
                                 "экранирует тот, кто его задаёт.")]
        private string path;

        /// <summary>Пустая цель: значения задаются в инспекторе.</summary>
        public QueryTarget()
        {
        }

        /// <summary>Цель, заданная кодом.</summary>
        public QueryTarget(QueryMethod method, string host, string path)
        {
            this.method = method;
            this.host = host;
            this.path = path;
        }

        /// <summary>HTTP-метод запроса.</summary>
        public QueryMethod Method => method;

        /// <summary>Имя хоста из настроек связи.</summary>
        public string Host => host;

        /// <summary>Путь относительно адреса хоста.</summary>
        public string Path => path;

        /// <summary>
        /// Новый собираемый запрос с методом, хостом и путём этой цели. Дальше цепочка как обычно: параметры,
        /// тело, обработчики, <c>Send</c>.
        /// </summary>
        public Query CreateQuery() => Network.Create(method).SetHost(host).SetPath(path);
    }
}
