using UnityEngine;
using Vortex.Core.AssetHandleSystem;
using Vortex.Core.DatabaseSystem.Model;
using Vortex.Sdk.GallerySpritesSystem.Bus;
using Vortex.Sdk.GallerySystem;

namespace Vortex.Sdk.GallerySpritesSystem.Models
{
    /// <summary>
    /// Арт-карточка галереи: одиночная запись базы, чьё содержимое — собственная копия указателя на полноэкранную
    /// картинку. Показ и скрытие передаёт шине показа пакета. В сохранение не входит: статус «открыта» живёт в метках
    /// <c>RecordMarksSystem</c>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <c>Name</c>, <c>Description</c> и <c>Icon</c> наследуются от <see cref="Record"/> и заново не объявляются. Имя
    /// записи — идентификатор карточки в галерее (метки, исключения, подмены превью); уникальность проверяет DataTests.
    /// </para>
    /// <para>
    /// <see cref="Show"/> и <see cref="Hide"/> только передают вызов шине показа пакета
    /// (<see cref="GallerySpriteCardBus"/>) — без своего состояния, подписок и логики.
    /// </para>
    /// <para>
    /// Полное имя типа хранится строкой в фильтрах видов галереи на сценах: переименование или перенос в другое
    /// пространство имён молча выбросит вид из этих фильтров.
    /// </para>
    /// </remarks>
    public sealed class GallerySpriteCard : Record, IGalleryCard
    {
        /// <summary>
        /// Полноэкранная картинка карточки — собственная копия указателя, независимая от пресета. Заполняется при
        /// создании модели из одноимённого свойства пресета; <c>null</c>, если в пресете указатель не задан.
        /// </summary>
        /// <remarks>
        /// Сеттер внутренний: вне сборки пакета указатель подменить нельзя. Загружать и освобождать картинку — только
        /// через контроллер пакета, не напрямую.
        /// </remarks>
        public AssetHandle<Sprite> Fullscreen { get; internal set; }

        /// <summary>Каталог статичен — в сохранение не входит.</summary>
        public override string GetDataForSave() => null;

        /// <summary>Каталог статичен — восстанавливать нечего.</summary>
        public override void LoadFromSaveData(string data)
        {
        }

        /// <summary>
        /// Попросить шину показа показать полноэкранную картинку карточки. Синхронно: загрузку, её отмену и ошибки
        /// ведёт просмотрщик. Нет просмотрщика — предупреждение в лог, просьба теряется. Метки не меняет, закрытость
        /// карточки не проверяет.
        /// </summary>
        public void Show() => GallerySpriteCardBus.RequestShow(this);

        /// <summary>
        /// Попросить шину показа скрыть картинку карточки; если она не текущая карточка просмотрщика (не показана и не
        /// загружается) — ничего не меняется. Закрытие
        /// по жесту игрока идёт через этот метод. Нет просмотрщика — предупреждение в лог.
        /// </summary>
        public void Hide() => GallerySpriteCardBus.RequestHide(this);
    }
}
