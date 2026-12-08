using UnityEngine;
using Vortex.Core.AssetHandleSystem;
using Vortex.Sdk.GallerySpritesSystem.Models;
using Vortex.Unity.DatabaseSystem.Presets;

namespace Vortex.Sdk.GallerySpritesSystem.Presets
{
    /// <summary>
    /// Шаблон арт-карточки в базе: базовые поля записи и указатель на полноэкранную картинку, хранимый полиморфно —
    /// способ хранения дизайнер выбирает в инспекторе. Сам пресет не грузится: при создании записи он отдаёт указатель
    /// в модель <see cref="GallerySpriteCard"/> по имени свойства, и модель получает свою копию.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Запись обязана быть одиночной (Singleton): записи MultiInstance в галерею не попадают. В базу пресет попадает,
    /// если помечен записью базы (пункт «Mark as DatabasePreset»).
    /// </para>
    /// <para>
    /// Других публичных свойств не добавлять: перенос в модель сверяет их имена без учёта регистра со всеми
    /// записываемыми свойствами модели; совпадение имени при другом типе — ошибка в логе и недозаполненная модель.
    /// </para>
    /// </remarks>
    [CreateAssetMenu(fileName = nameof(GallerySpriteCard), menuName = "Database/Gallery/Sprite")]
    public sealed class GallerySpriteCardPreset : RecordPreset<GallerySpriteCard>
    {
        [SerializeReference] private AssetHandle<Sprite> fullscreen;

        /// <summary>
        /// Шаблон указателя на полноэкранную картинку; <c>null</c>, если не задан. Модель получает свою копию при
        /// создании записи — имя и тип совпадают с <see cref="GallerySpriteCard.Fullscreen"/>, переименовывать вместе.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Указатель пресета не загружать и не освобождать — ни в игре, ни в редакторе: загруженное состояние
        /// скопировалось бы в модель. Картинку грузят через копию в модели и контроллер пакета.
        /// </para>
        /// <para>
        /// Прямая ссылка держит картинку в памяти, пока живут пресет или модель. Ленивая подгрузка в проекте без пакета
        /// Addressables десериализуется в <c>null</c>.
        /// </para>
        /// </remarks>
        public AssetHandle<Sprite> Fullscreen => fullscreen;
    }
}
