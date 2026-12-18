using Vortex.Unity.ResourceSyncSystem.Model.Content;

namespace Vortex.Sdk.BannersSystem.Model.Content
{
    /// <summary>
    /// Вид «файл баннера»: строка записи кэша ResourceSync — ссылка <c>rsfile:&lt;sha256&gt;</c> на последний
    /// скачанный файл картинки баннера.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Аргумент запроса провайдера этого вида — ключ файла: <c>&lt;длина версии&gt;:&lt;версия&gt;&lt;адрес&gt;</c>,
    /// где длина — десятичное число из ASCII-цифр без ведущих нулей, в единицах UTF-16; версия — непрозрачная строка
    /// (может быть пустой); адрес — полный адрес картинки <c>http</c>/<c>https</c>.</item>
    /// <item>Провайдер вида обязан при удаче вернуть ссылку <c>rsfile:</c> (хранилище <c>StringExtFile</c>): пакет
    /// берёт её из итога запуска и держит в своём источнике ссылок. Проверку содержимого файла задаёт провайдер,
    /// вид формат картинки не гарантирует.</item>
    /// <item>Пакет баннеров запись этого вида не читает: она держит один файл до следующей загрузки.</item>
    /// <item>Тип служит только маркером вида: экземпляров не создаётся.</item>
    /// </list>
    /// </remarks>
    public sealed class BannerFileContent : ResourceContent
    {
        private BannerFileContent()
        {
        }
    }
}
