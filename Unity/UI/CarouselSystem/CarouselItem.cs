using UnityEngine;
using Vortex.Core.Extensions.ReactiveValues;
using Vortex.Unity.Extensions.ReactiveValues;

namespace Vortex.Unity.UI.CarouselSystem
{
    /// <summary>
    /// Построенный экземпляр элемента карусели (оригинал и клон равноправны): ключ записи, корень экземпляра,
    /// размер и базовая позиция на полосе, три сигнала, которые карусель транслирует в его хранилище.
    /// </summary>
    /// <remarks>
    /// Логики нет: значения меняет контроллер-сеттер карусели. Сигналы создаются один раз без владельца
    /// и запираются ключом контроллера через <see cref="SetOwner"/>.
    /// Длины и позиции — в локальных единицах полосы вдоль оси прокрутки.
    /// </remarks>
    internal sealed class CarouselItem
    {
        /// <summary>Ключ записи списка, из которой построен экземпляр.</summary>
        public string Key { get; internal set; }

        /// <summary>Корень экземпляра.</summary>
        public RectTransform Rect { get; internal set; }

        /// <summary>Размер экземпляра по оси прокрутки — снимок на момент построения.</summary>
        public float Size { get; internal set; }

        /// <summary>Базовая позиция центра экземпляра на полосе, от её начала.</summary>
        public float Position { get; internal set; }

        /// <summary>Удалённость центра экземпляра от центра карусели, 0…1.</summary>
        public FloatData Distance { get; internal set; } = new(0f);

        /// <summary>Смещение центра экземпляра от центра карусели по осям, каждая компонента −1…1.</summary>
        public Vector2Data Offset { get; internal set; } = new(Vector2.zero);

        /// <summary>Фокус: экземпляр — цель прокрутки.</summary>
        public BoolData Focus { get; internal set; } = new(false);

        /// <summary>
        /// Закрывает сигналы экземпляра за владельцем: менять их сможет только он.
        /// </summary>
        internal void SetOwner(object owner)
        {
            Distance.SetOwner(owner);
            Offset.SetOwner(owner);
            Focus.SetOwner(owner);
        }
    }
}
