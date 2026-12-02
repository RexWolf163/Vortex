using System.Collections.Generic;
using Vortex.Core.Extensions.ReactiveValues;

namespace Vortex.Unity.UI.CarouselSystem
{
    /// <summary>
    /// Динамическое состояние одной карусели: построенные экземпляры в порядке раскладки, длина полосы,
    /// цель прокрутки, текущая точка прокрутки и публикуемый текущий ключ.
    /// </summary>
    /// <remarks>
    /// Логики нет: значения меняет контроллер-сеттер карусели. Инвариант держит один сеттер цели:
    /// <see cref="CurrentKey"/> равен ключу <see cref="Target"/>, фокус — только у <see cref="Target"/>.
    /// Пусто: <see cref="Target"/> = <c>null</c>, <see cref="CurrentKey"/> = <c>""</c>.
    /// Модель живёт всё время жизни карусели: внешний UI держит ссылку на <see cref="CurrentKey"/>.
    /// Длины и позиции — в локальных единицах полосы вдоль оси прокрутки.
    /// </remarks>
    internal sealed class CarouselModel
    {
        /// <summary>Построенные экземпляры в порядке раскладки (с проходами клонов). Заменяется целиком.</summary>
        public IReadOnlyList<CarouselItem> Items { get; internal set; } = new CarouselItem[0];

        /// <summary>
        /// Длина полосы: сумма размеров экземпляров и отступов между ними. В зацикленном режиме — период,
        /// с отступом на шве «последний → первый».
        /// </summary>
        public float StripLength { get; internal set; }

        /// <summary>Цель прокрутки — экземпляр в фокусе. Запоминается для повторного включения.</summary>
        public CarouselItem Target { get; internal set; }

        /// <summary>Текущая точка прокрутки: координата полосы (от её начала), стоящая в центре карусели.</summary>
        public float Scroll { get; internal set; }

        /// <summary>Ключ цели прокрутки — публикуемый канал для внешнего UI.</summary>
        public StringData CurrentKey { get; internal set; } = new(string.Empty);

        /// <summary>
        /// Закрывает публикуемый ключ за владельцем: менять его сможет только он.
        /// </summary>
        internal void SetOwner(object owner) => CurrentKey.SetOwner(owner);
    }
}
