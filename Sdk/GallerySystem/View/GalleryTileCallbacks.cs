using System;

namespace Vortex.Sdk.GallerySystem.View
{
    /// <summary>
    /// Уведомление плитки виджету галереи: «карточку на плитке показали».
    /// </summary>
    /// <remarks>
    /// Создаёт только виджет галереи, замыкая в уведомлении свою карточку; плитка уведомление лишь вызывает.
    /// Передаётся в данные элемента пула своим типом, а не голым <see cref="Action"/>: элемент пула отдаёт данные по типу,
    /// и голый делегат был бы неотличим от любого другого.
    /// </remarks>
    public sealed class GalleryTileCallbacks
    {
        /// <summary>«Карточку на плитке показали» — уведомление после показа. Не null: виджет передаёт всегда.</summary>
        public Action OnShown { get; }

        /// <summary>Создаёт уведомление плитки. Вызывает только виджет галереи.</summary>
        /// <param name="onShown">Уведомление «карточку на плитке показали».</param>
        internal GalleryTileCallbacks(Action onShown)
        {
            OnShown = onShown;
        }
    }
}
