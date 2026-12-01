using UnityEngine;
using Vortex.Sdk.BannersSystem.Model;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Vortex.Sdk.BannersSystem.Controllers
{
    /// <summary>
    /// Переход по ссылке баннера: в WebGL — в той же вкладке, иначе — средствами платформы.
    /// </summary>
    /// <remarks>
    /// Принимает баннер, а не строку: открывается только ссылка, проверенная конструктором <see cref="Banner"/>
    /// (абсолютная <c>http</c>/<c>https</c>). Функция WebGL — из <c>Plugins/WebGL/VortexBannersOpenUrl.jslib</c>;
    /// имя уникально, чтобы не совпасть с функциями проекта.
    /// </remarks>
    internal static class BannerLinkOpener
    {
        /// <summary>Открыть ссылку баннера.</summary>
        internal static void Open(Banner banner)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            VortexBannersOpenUrlSameTab(banner.Link);
#else
            Application.OpenURL(banner.Link);
#endif
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void VortexBannersOpenUrlSameTab(string url);
#endif
    }
}
