using UnityEngine;
using Vortex.Core.ResourceSyncSystem.Bus;
using Vortex.Unity.ResourceSyncSystem.Attributes;

namespace Vortex.Unity.ResourceSyncSystem.Handlers
{
    /// <summary>
    /// Компонент запуска провайдера по ключу из сцены и событий интерфейса (<c>UnityEvent</c>, <c>UnityEvent&lt;string&gt;</c>).
    /// </summary>
    /// <remarks>
    /// Есть всегда: при выключенном пакете запуск даёт событие неудачи «пакет выключен». Аргумент из инспектора —
    /// пустая строка, а не <c>null</c>: это не «запуск при старте». Неизвестный ключ — исключение шины.
    /// </remarks>
    public sealed class ResourceRequestHandler : MonoBehaviour
    {
        [SerializeField, ResourceKey, Tooltip("Ключ провайдера ресурса.")]
        private string key;

        [SerializeField, Tooltip("Аргумент запуска для провайдера.")]
        private string data;

        /// <summary>Запустить провайдер с аргументом из инспектора.</summary>
        public void Request() => ResourceSync.Request(key, data);

        /// <summary>Запустить провайдер с аргументом вызова (для <c>UnityEvent&lt;string&gt;</c>).</summary>
        public void Request(string data) => ResourceSync.Request(key, data);
    }
}
