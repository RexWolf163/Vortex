#if USING_VORTEX_RESOURCE_SYNC
using System;
using Vortex.Core.Extensions.LogicExtensions;
using Vortex.Core.NetworkSystem.Controllers;
using Vortex.Core.NetworkSystem.Model;
using Vortex.Core.NetworkSystem.Model.Enums;
using Vortex.Core.ResourceSyncSystem.Model;
using Vortex.Sdk.BannersSystem.Model;
using Vortex.Sdk.BannersSystem.Model.Content;
using Vortex.Unity.ResourceSyncSystem.Providers;

namespace Vortex.Sdk.BannersSystem.Providers
{
    /// <summary>
    /// Провайдер ResourceSync вида «файл баннера»: аргумент запроса — ключ файла (версия + полный адрес картинки);
    /// удачное непустое тело кладётся в хранилище файлов, значение записи — ссылка <c>rsfile:&lt;sha256&gt;</c>.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Адрес запроса — полный адрес из ключа (<c>SetUrl</c>); путь цели сбрасывается, чтобы не приклеиться к
    /// адресу. Хост цели в ассете ResourceSync всё равно обязателен (проверка ассета), но не используется; правила
    /// хоста сети (выключение, окружения) к полному адресу не применяются.</item>
    /// <item>Формат картинки не проверяется (решение О2): не картинка выявится при показе. 304 — отказ: условных
    /// запросов нет, а запись держит другой файл.</item>
    /// <item>Аргумент не разбирается как ключ файла — исключение; ResourceSync превращает его в неудачу «не
    /// отправлено» с ошибкой в лог.</item>
    /// <item>Запись держит один файл до следующей загрузки; пакет баннеров её не читает — ссылку берёт из итога.</item>
    /// </list>
    /// </remarks>
    [Serializable]
    public sealed class BannerFileProvider : ResourceProvider<BannerFileContent>
    {
        /// <inheritdoc />
        protected override void CreateQuery(Query query, string data)
        {
            if (!BannerFileKey.TryParse(data, out _, out var address, out var error))
                throw new ArgumentException($"[Banners] аргумент запроса файла не ключ файла: {error}.", nameof(data));

            query.SetUrl(address).SetPath(string.Empty);
        }

        /// <inheritdoc />
        public override ResourceParseResult Parse(Query completed, string data, string cached)
        {
            if (completed.Outcome.Value != QueryOutcome.Success)
                return ResourceParseResult.Failed($"Итог сети: {completed.Outcome.Value}.");

            var bytes = completed.Result.Bytes;
            if (bytes == null || bytes.Length == 0)
                return ResourceParseResult.Failed("Пустое тело ответа — файла нет.");

            return ResourceParseResult.Success(bytes.PutFile());
        }
    }
}
#endif
