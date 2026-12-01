#if USING_VORTEX_RESOURCE_SYNC
using System;
using Vortex.Sdk.BannersSystem.Model.Content;
using Vortex.Unity.ResourceSyncSystem.Providers;

namespace Vortex.Sdk.BannersSystem.Providers
{
    /// <summary>
    /// Провайдер ResourceSync вида «набор баннеров»: тело ответа — словарь записи баннеров (схема —
    /// <see cref="BannerSetContent"/>), запись — строка в формате сериализатора Vortex.
    /// </summary>
    /// <remarks>
    /// Картинки баннеров (base64 PNG/JPG) по умолчанию выносятся в файлы хранилища, в записи — ссылки
    /// <c>rsfile:&lt;sha256&gt;</c>: сохранение не растёт от картинок, читатель баннеров понимает ссылку сам. Схему
    /// записи провайдер не проверяет — её проверяет разбор при показе (отказ набору).
    /// </remarks>
    [Serializable]
    public sealed class BannerSetProvider : DictionaryProvider<BannerSetContent>
    {
        /// <summary>Создать провайдер: картинки — в файлы.</summary>
        public BannerSetProvider() : base(true)
        {
        }
    }
}
#endif
