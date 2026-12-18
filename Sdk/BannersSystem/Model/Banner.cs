using System;
using UnityEngine;

namespace Vortex.Sdk.BannersSystem.Model
{
    /// <summary>
    /// Баннер набора: неизменяемые данные показа, проверенные при создании — ключ, готовые спрайты (основной
    /// и при наведении) и ссылка перехода.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Годность ключа и ссылки — правила формата записи (<see cref="BannerEntryFormat.IsValidKey"/>,
    /// <see cref="BannerEntryFormat.IsValidLink"/>), единые для конструктора, разбора записи и самопроверки пресета.
    /// Непроверенные данные (запись сервера) проверяются ими до конструктора: исключение конструктора — ошибка
    /// программиста, а не путь отказа набору.</item>
    /// <item>Картинка обязательна (ТЗ 1.1): без неё Unity молча рисует пустой прямоугольник, поэтому её отсутствие —
    /// fail-fast, а не проверка «на всякий случай».</item>
    /// <item><see cref="Hover"/> уже подставлен: нет картинки при наведении — основная.</item>
    /// <item>Спрайтами баннер не владеет. Баннер с картинками из записи создаёт и потребляет одна вьюшка — она же
    /// освобождает созданные для него объекты.</item>
    /// <item>Уникальность ключей в наборе — правило между баннерами, его проверяет разбор и самопроверка пресета.</item>
    /// </list>
    /// </remarks>
    public sealed class Banner
    {
        /// <summary>Ключ баннера: непустой, без разделителя порядка.</summary>
        public string Key { get; }

        /// <summary>Основная картинка.</summary>
        public Sprite Image { get; }

        /// <summary>Картинка при наведении; если не задана — основная.</summary>
        public Sprite Hover { get; }

        /// <summary>Ссылка перехода: исходный текст абсолютного адреса <c>http</c>/<c>https</c>.</summary>
        public string Link { get; }

        /// <summary>Создать баннер.</summary>
        /// <param name="key">Ключ: годен по <see cref="BannerEntryFormat.IsValidKey"/>.</param>
        /// <param name="image">Основная картинка: обязательна.</param>
        /// <param name="hover">Картинка при наведении: необязательна.</param>
        /// <param name="link">Ссылка: годна по <see cref="BannerEntryFormat.IsValidLink"/>.</param>
        /// <exception cref="ArgumentException">Ключ или ссылка не годны.</exception>
        /// <exception cref="ArgumentNullException">Нет основной картинки.</exception>
        public Banner(string key, Sprite image, Sprite hover, string link)
        {
            if (!BannerEntryFormat.IsValidKey(key))
                throw Fail(new ArgumentException(
                    $"[Banner] Ключ «{key}» не годен: нужен непустой ключ без «{BannerEntryFormat.OrderSeparator}».",
                    nameof(key)));
            if (image == null)
                throw Fail(new ArgumentNullException(nameof(image), $"[Banner] «{key}»: нет основной картинки."));
            if (!BannerEntryFormat.IsValidLink(link))
                throw Fail(new ArgumentException(
                    $"[Banner] «{key}»: ссылка «{link}» не годна — нужен абсолютный адрес http/https.",
                    nameof(link)));

            Key = key;
            Image = image;
            Hover = hover != null ? hover : image;
            Link = link;
        }

        private static Exception Fail(Exception exception)
        {
            Debug.LogError(exception.Message);
            return exception;
        }
    }
}
