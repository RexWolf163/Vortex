using Vortex.Sdk.BannersSystem.Bus;
using Vortex.Sdk.BannersSystem.Model;

namespace Vortex.Sdk.BannersSystem.Controllers
{
    /// <summary>
    /// Клик по баннеру ротатора или одиночной вьюшки: событие клика, затем переход по ссылке (ТЗ 1.5, 2.3 п.5).
    /// </summary>
    /// <remarks>
    /// Подписчик события может выключить вьюшку (её объекты освобождаются) — переход читает только строку ссылки
    /// баннера. Клик по точке выбора сюда не идёт.
    /// </remarks>
    internal static class BannerClickController
    {
        /// <summary>Поднять событие клика по ключу баннера и открыть его ссылку.</summary>
        internal static void Click(Banner banner)
        {
            BannersBus.RaiseClick(banner.Key);
            BannerLinkOpener.Open(banner);
        }
    }
}
