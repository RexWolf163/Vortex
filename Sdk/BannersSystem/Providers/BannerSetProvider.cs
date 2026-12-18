#if USING_VORTEX_RESOURCE_SYNC
using System;
using Vortex.Sdk.BannersSystem.Model.Content;
using Vortex.Unity.ResourceSyncSystem.Providers;

namespace Vortex.Sdk.BannersSystem.Providers
{
    /// <summary>
    /// Провайдер ResourceSync вида «набор баннеров» (манифест): тело ответа — словарь записи баннеров (схема —
    /// <see cref="BannerSetContent"/>), запись — строка в формате сериализатора Vortex.
    /// </summary>
    /// <remarks>
    /// Картинки в манифесте — полные адреса; файлы скачивает пакет баннеров. Вынос base64-картинок в файлы
    /// (<c>storeImagesInFiles</c>) по умолчанию выключен: адреса не base64. Схему записи провайдер не проверяет — её
    /// проверяет разбор манифеста (отказ манифесту). Запускать в режиме «при старте и по запросу»: синхронизация
    /// начинается по итогу манифеста.
    /// </remarks>
    [Serializable]
    public sealed class BannerSetProvider : DictionaryProvider<BannerSetContent>
    {
        /// <summary>Создать провайдер: значения — как есть.</summary>
        public BannerSetProvider() : base(false)
        {
        }
    }
}
#endif
