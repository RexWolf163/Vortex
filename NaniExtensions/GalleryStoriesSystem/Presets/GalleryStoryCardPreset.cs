using Naninovel;
using UnityEngine;
using Vortex.NaniExtensions.GalleryStoriesSystem.Models;
using Vortex.Unity.DatabaseSystem.Presets;

namespace Vortex.NaniExtensions.GalleryStoriesSystem.Presets
{
    /// <summary>
    /// Шаблон сюжетной карточки в базе: базовые поля записи и путь сценария Naninovel строкой (не ссылкой: Naninovel
    /// выгружает загруженные сценарии, и ссылка становится недействительной). Пресет сценарий не проигрывает — при
    /// создании записи он отдаёт путь в <see cref="GalleryStoryCard"/> по имени свойства.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Запись обязана быть одиночной (Singleton): записи MultiInstance в галерею не попадают. В базу пресет попадает, если
    /// помечен записью базы.
    /// </para>
    /// <para>
    /// Имя записи обязано совпадать с id катсцены; его ставит фабрика катсцен.
    /// </para>
    /// <para>
    /// Других публичных свойств не добавлять: перенос в модель сверяет их имена без учёта регистра со всеми
    /// записываемыми свойствами модели; совпадение имени при другом типе — ошибка в логе и недозаполненная модель.
    /// </para>
    /// </remarks>
    [CreateAssetMenu(fileName = nameof(GalleryStoryCard), menuName = "Database/Gallery/Story")]
    public sealed partial class GalleryStoryCardPreset : RecordPreset<GalleryStoryCard>
    {
        [SerializeField, ResourcePopup(ScriptsConfiguration.DefaultPathPrefix)]
        private string scriptPath;

        /// <summary>
        /// Ресурсный путь сценария Naninovel (не путь ассета); пуст (пустая строка или <c>null</c>), если сценарий не
        /// выбран.
        /// </summary>
        /// <remarks>
        /// Имя и тип совпадают с <see cref="GalleryStoryCard.ScriptPath"/> — переименовывать вместе.
        /// </remarks>
        public string ScriptPath => scriptPath;
    }
}
