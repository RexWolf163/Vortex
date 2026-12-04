using System.Threading;
using UnityEngine;
using Vortex.Core.AssetHandleSystem;
using Vortex.Core.DatabaseSystem.Model;
using Vortex.Sdk.GallerySpritesSystem.Bus;
using Vortex.Sdk.GallerySpritesSystem.Presets;
using Vortex.Sdk.GallerySystem;

namespace Vortex.Sdk.GallerySpritesSystem.Models
{
    /// <summary>
    /// Модель художественной карточки-спрайта галлереи. Реализация <see cref="IGalleryEntry"/>
    /// для GallerySystem — попадает в галлерейный пул через <c>GalleryView</c> и стандартный
    /// <c>Database.GetRecords(typeof(IGalleryEntry))</c>.
    ///
    /// Fullscreen-ассет обёрнут в <see cref="AssetHandle{T}"/>: дизайнер per-preset выбирает
    /// <c>DirectAssetHandle&lt;Sprite&gt;</c> или <c>AddressableAssetHandle&lt;Sprite&gt;</c>.
    /// Handle-инстанс модели — независимый deep-clone от инстанса пресета (см. <see cref="Fullscreen"/>).
    ///
    /// Загрузка и освобождение handle — через extension-контроллер <c>GallerySpriteController</c>
    /// (<c>LoadFullscreenAsync</c> / <c>ReleaseFullscreen</c>). Внешние потребители работают с моделью
    /// как с обычным IGalleryEntry.
    /// </summary>
    public class GallerySpriteModel : Record, IGalleryEntry
    {
        // GuidPreset, Name, Description и Icon (превью в галлерее) унаследованы от Record.

        /// <summary>
        /// Fullscreen-ассет карточки. Заполняется базовым <c>RecordPreset&lt;T&gt;.GetData()</c> из одноимённого
        /// <see cref="GallerySpritePreset.Fullscreen"/>: тот вызывает общий <c>ObjectExtCopy.CopyFrom</c> (свой
        /// <c>CopyFrom</c> модели он не видит — вызов на <c>T : Record</c> привязан к расширению), который копирует
        /// публичные свойства по имени через <c>DeepCopy</c> — у модели свой инстанс handle и своё состояние
        /// загрузки. Сеттер internal: подменить handle вне сборки пакета нельзя. Грузить и отпускать — через
        /// <c>GallerySpriteController</c>.
        /// </summary>
        public AssetHandle<Sprite> Fullscreen { get; internal set; }

        /// <summary>Каталог статичен, в тело сейва не входит. Статус «разблокирована» живёт в RecordMarksSystem.</summary>
        public override string GetDataForSave() => null;

        /// <summary>Каталог статичен — восстанавливать нечего.</summary>
        public override void LoadFromSaveData(string data)
        {
        }

        /// <summary>IGalleryEntry.Show — синхронный. Внутри — только зов bus.</summary>
        public void Show() => Show(CancellationToken.None);

        /// <summary>Overload с CancellationToken — для потребителей со своим токеном отмены.</summary>
        public void Show(CancellationToken ct) => GallerySpritesBus.RequestShow(this, ct);

        /// <summary>IGalleryEntry.Hide — синхронный. Внешний триггер закрытия fullscreen'а.</summary>
        public void Hide() => GallerySpritesBus.RequestHide(this);
    }
}
