using Vortex.Unity.ResourceSyncSystem.Model.Content;

namespace Vortex.Sdk.BannersSystem.Model.Content
{
    /// <summary>
    /// Вид «набор баннеров»: строка записи кэша ResourceSync — словарь «строка → строка» в формате сериализатора
    /// Vortex (<c>SerializeProperties</c>), описывающий набор баннеров.
    /// </summary>
    /// <remarks>
    /// <para>Схема словаря — контракт вида: провайдер этого вида пишет её, пакет баннеров читает.</para>
    /// <list type="bullet">
    /// <item><c>&lt;ключ&gt;.sprite</c> — основная картинка, обязательна;</item>
    /// <item><c>&lt;ключ&gt;.hover</c> — картинка при наведении, необязательна;</item>
    /// <item><c>&lt;ключ&gt;.link</c> — абсолютный адрес <c>http</c>/<c>https</c>, обязателен;</item>
    /// <item><c>order</c> — ключи баннеров через <c>,</c>: порядок показа; необязателен.</item>
    /// </list>
    /// <para>
    /// Ключ баннера — всё до последней <c>.</c> в ключе словаря; ключ не пуст и не содержит <c>,</c>.
    /// Неизвестные поля игнорируются. Значения картинок — непрозрачная строка: в картинку её превращает читатель
    /// вида; какие формы значения он понимает, задаёт он, а не вид.
    /// </para>
    /// <para>Тип служит только маркером вида: экземпляров не создаётся.</para>
    /// </remarks>
    public sealed class BannerSetContent : ResourceContent
    {
        private BannerSetContent()
        {
        }
    }
}
