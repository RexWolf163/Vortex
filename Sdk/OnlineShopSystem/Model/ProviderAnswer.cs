using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Vortex.Sdk.OnlineShopSystem.Model
{
    /// <summary>
    /// Ответ площадки на запрос списка: полученный список либо «ответа нет». Пустой список — тоже ответ: площадка
    /// уверенно сообщила, что записей нет. Нет входа или связи, данные площадки ещё не загружены или список получен
    /// не целиком — «ответа нет». Значение по умолчанию — «ответа нет».
    /// </summary>
    /// <typeparam name="T">Неизменяемая запись списка: <see cref="PaidRecord"/>, <see cref="GoodsPrice"/></typeparam>
    public readonly struct ProviderAnswer<T> where T : class
    {
        private readonly ReadOnlyCollection<T> _items;

        private ProviderAnswer(ReadOnlyCollection<T> items) => _items = items;

        /// <summary>Площадка ответила, список получен</summary>
        public bool HasAnswer => _items != null;

        /// <summary>Полученный список; может быть пустым</summary>
        /// <exception cref="InvalidOperationException">Ответа нет: сначала проверяется <see cref="HasAnswer"/></exception>
        public IReadOnlyList<T> Items => _items ?? throw new InvalidOperationException(
            $"Ответ площадки ({typeof(T).Name}): чтение списка, когда ответа нет.");

        /// <summary>Ответа нет. Причину пишет в лог провайдер</summary>
        public static ProviderAnswer<T> NoAnswer => default;

        /// <summary>Список получен целиком</summary>
        /// <param name="items">
        /// Записи; копируются. Пустой список — только если площадка уверенно ответила, что записей нет; иначе
        /// <see cref="NoAnswer"/>
        /// </param>
        /// <exception cref="ArgumentNullException">Нет списка</exception>
        /// <exception cref="ArgumentException">Пустой элемент в списке</exception>
        public static ProviderAnswer<T> Received(IReadOnlyList<T> items)
        {
            if (items == null)
                throw new ArgumentNullException(nameof(items));

            var copy = new List<T>(items.Count);
            foreach (var item in items)
                copy.Add(item ?? throw new ArgumentException(
                    $"Ответ площадки ({typeof(T).Name}): пустой элемент в списке.", nameof(items)));

            return new ProviderAnswer<T>(new ReadOnlyCollection<T>(copy));
        }
    }
}
