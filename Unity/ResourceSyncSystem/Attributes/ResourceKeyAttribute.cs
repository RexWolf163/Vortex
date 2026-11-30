using System;
using UnityEngine;
using Vortex.Unity.ResourceSyncSystem.Model.Content;

namespace Vortex.Unity.ResourceSyncSystem.Attributes
{
    /// <summary>
    /// Метка строкового поля «ключ провайдера ресурсов»: в редакторе поле рисуется выпадающим списком ключей
    /// провайдеров ассета настроек, отфильтрованным по виду содержимого. Без фильтра — все виды.
    /// </summary>
    /// <remarks>
    /// Атрибут есть всегда, в том числе при выключенном пакете: тогда поле рисуется обычной строкой. Значение
    /// атрибут не проверяет. Фильтр пропускает и наследников указанного вида.
    /// </remarks>
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class ResourceKeyAttribute : PropertyAttribute
    {
        /// <summary>Вид содержимого, ключи которого показывает список (с наследниками).</summary>
        public Type ContentKind { get; }

        /// <summary>Все ключи, любого вида.</summary>
        public ResourceKeyAttribute() : this(typeof(ResourceContent))
        {
        }

        /// <summary>Ключи провайдеров вида <paramref name="contentKind"/> и его наследников.</summary>
        /// <param name="contentKind">Наследник <see cref="ResourceContent"/>.</param>
        public ResourceKeyAttribute(Type contentKind)
        {
            if (contentKind == null)
                throw new ArgumentNullException(nameof(contentKind));
            if (!typeof(ResourceContent).IsAssignableFrom(contentKind))
                throw new ArgumentException(
                    $"[ResourceKey] {contentKind.Name} — не вид содержимого: нужен наследник {nameof(ResourceContent)}.",
                    nameof(contentKind));
            ContentKind = contentKind;
        }
    }
}
