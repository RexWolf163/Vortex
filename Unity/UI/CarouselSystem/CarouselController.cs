using System.Collections.Generic;
using UnityEngine;

namespace Vortex.Unity.UI.CarouselSystem
{
    /// <summary>
    /// Единственная точка записи моделей карусели (замок, фабрика экземпляра, сеттеры меняющихся свойств,
    /// инвариант цели) и вычисление раскладки и сигналов полосы, записываемое через эти сеттеры.
    /// </summary>
    /// <remarks>
    /// Состояния, кроме ключа владельца, нет. Порядок вызовов (построение, смена цели, прокрутка) задаёт
    /// карусель; предусловия настроек проверяет она же.
    /// </remarks>
    internal static partial class CarouselController
    {
        /// <summary>Ключ владельца всех реактивов карусели.</summary>
        private static readonly object Key = new();

        /// <summary>
        /// Создаёт экземпляр с неизменяемыми за его жизнь данными и сразу запирает его сигналы.
        /// </summary>
        /// <param name="key">Ключ записи списка.</param>
        /// <param name="rect">Корень построенного экземпляра.</param>
        /// <param name="size">Размер экземпляра по оси прокрутки.</param>
        internal static CarouselItem CreateItem(string key, RectTransform rect, float size)
        {
            var item = new CarouselItem { Key = key, Rect = rect, Size = size };
            item.Lock();
            return item;
        }

        private static void Lock(this CarouselItem item) => item.SetOwner(Key);

        /// <summary>Запирает публикуемый ключ модели карусели.</summary>
        internal static void Lock(this CarouselModel model) => model.SetOwner(Key);

        /// <summary>Заменяет список экземпляров целиком. Цель не трогает — порядок вызовов задаёт карусель.</summary>
        internal static void SetItems(this CarouselModel model, IReadOnlyList<CarouselItem> items) =>
            model.Items = items;

        /// <summary>Текущая точка прокрутки: координата полосы в центре карусели.</summary>
        internal static void SetScroll(this CarouselModel model, float scroll) => model.Scroll = scroll;

        /// <summary>
        /// Меняет цель прокрутки и держит инвариант: фокус — только у цели, <see cref="CarouselModel.CurrentKey"/> —
        /// её ключ (<c>""</c>, если цели нет).
        /// </summary>
        /// <remarks>
        /// Если подписчик сигнала сменил цель изнутри (повторный вход), оставшиеся шаги этого вызова пропускаются:
        /// состояние уже записал вложенный вызов.
        /// </remarks>
        internal static void SetTarget(this CarouselModel model, CarouselItem target)
        {
            if (ReferenceEquals(model.Target, target))
                return;

            var previous = model.Target;
            model.Target = target;

            previous?.Focus.Set(false, Key);
            if (!ReferenceEquals(model.Target, target))
                return;

            target?.Focus.Set(true, Key);
            if (!ReferenceEquals(model.Target, target))
                return;

            model.CurrentKey.Set(target?.Key ?? string.Empty, Key);
        }
    }
}
