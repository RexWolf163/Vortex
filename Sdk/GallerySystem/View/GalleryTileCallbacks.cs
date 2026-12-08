using System;

namespace Vortex.Sdk.GallerySystem.View
{
    /// <summary>
    /// Уведомления плитки виджету галереи: «плитку выделили» и «карточку на плитке показали».
    /// </summary>
    /// <remarks>
    /// Создаёт только виджет галереи, замыкая в уведомлениях свою карточку; плитка уведомления лишь вызывает.
    /// Передаётся в данные элемента пула одним объектом: элемент пула отдаёт данные по типу, и два отдельных
    /// <see cref="Action"/> были бы неразличимы.
    /// </remarks>
    public sealed class GalleryTileCallbacks
    {
        /// <summary>«Плитку выделили». Не null: виджет передаёт всегда.</summary>
        public Action OnSelected { get; }

        /// <summary>«Карточку на плитке показали» — уведомление после показа. Не null: виджет передаёт всегда.</summary>
        public Action OnShown { get; }

        /// <summary>Создаёт набор уведомлений плитки. Вызывает только виджет галереи.</summary>
        /// <param name="onSelected">Уведомление «плитку выделили».</param>
        /// <param name="onShown">Уведомление «карточку на плитке показали».</param>
        internal GalleryTileCallbacks(Action onSelected, Action onShown)
        {
            OnSelected = onSelected;
            OnShown = onShown;
        }
    }
}
