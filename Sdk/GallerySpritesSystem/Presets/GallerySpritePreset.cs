using UnityEngine;
using Vortex.Core.AssetHandleSystem;
using Vortex.Sdk.GallerySpritesSystem.Models;
using Vortex.Unity.DatabaseSystem.Presets;

namespace Vortex.Sdk.GallerySpritesSystem.Presets
{
    /// <summary>
    /// Пресет художественной карточки-спрайта галлереи. Наследует базовые поля
    /// <c>RecordPreset&lt;T&gt;</c>: Guid, Name, Description, Icon (превью).
    ///
    /// Собственное поле — полиморфный <see cref="AssetHandle{T}"/> для fullscreen-ассета.
    /// Дизайнер выбирает конкретную реализацию (`DirectAssetHandle` или
    /// `AddressableAssetHandle`) через Odin `[SerializeReference]`-picker.
    /// </summary>
    [CreateAssetMenu(fileName = "GallerySpritePreset",
                     menuName = "Database/Gallery/Sprite")]
    public class GallerySpritePreset : RecordPreset<GallerySpriteModel>
    {
        [SerializeReference] private AssetHandle<Sprite> fullscreen;

        /// <summary>
        /// Handle-шаблон fullscreen-ассета. Имя совпадает с <see cref="GallerySpriteModel.Fullscreen"/>: базовый
        /// <c>RecordPreset&lt;T&gt;.GetData()</c> копирует публичные свойства пресета в модель по имени, через
        /// <c>DeepCopy</c> — runtime-инстанс модели получает своё состояние загрузки (<c>_cached</c>) и не
        /// разделяет его с пресетом.
        /// </summary>
        public AssetHandle<Sprite> Fullscreen => fullscreen;
    }
}
