using System.Collections.Generic;
using UnityEngine;
using Vortex.Sdk.BannersSystem.Model;
using Vortex.Sdk.BannersSystem.Model.Content;
using Vortex.Sdk.BannersSystem.Readers;
using Vortex.Unity.CoreAssetsSystem;
using Vortex.Unity.ResourceSyncSystem.Attributes;

namespace Vortex.Sdk.BannersSystem.Presets
{
    /// <summary>
    /// Настройки набора баннеров проекта: ключ записи ResourceSync, ключ провайдера файлов ResourceSync, режим
    /// слияния записи с дефолтным набором, дефолтный набор и читатель картинок записи.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Ассет ядра: один на проект, создаётся в <c>Assets/Resources/Settings/</c> при авторежиме создания ассетов
    /// (иначе — меню «Tools/Vortex/Debug/Check Core Assets»). Два ассета и больше — ошибка загрузки.</item>
    /// <item>В рантайме не меняется. Имена полей — формат ассета.</item>
    /// <item>Читатель по умолчанию задаёт инициализатор поля при создании ассета; существующий ассет при создании не
    /// перезаписывается.</item>
    /// <item>Спрайты дефолтного набора лежат в ассете из <c>Resources</c>: они всегда входят в сборку и находятся
    /// в памяти вместе с пресетом.</item>
    /// <item>При выключенном пакете ассет остаётся без скрипта; данные на диске сохраняются.</item>
    /// <item>Проверка настроек в редакторе объявляется в этой же сборке — поэтому класс <c>partial</c>.</item>
    /// </list>
    /// </remarks>
    public sealed partial class BannerSetPreset : ScriptableObject, ICoreAsset
    {
        [SerializeField, ResourceKey(typeof(BannerSetContent))]
        [Tooltip("Ключ записи ResourceSync вида «набор баннеров». Пусто — всегда дефолтный набор.")]
        private string resourceKey;

        [SerializeField, ResourceKey(typeof(BannerFileContent))]
        [Tooltip("Ключ провайдера ResourceSync вида «файл баннера»: скачивает картинки манифеста. Обязателен, если " +
                 "задан ключ записи: пусто — синхронизация выключена (ошибка самопроверки и одна ошибка в лог при старте).")]
        private string fileResourceKey;

        [SerializeField, Tooltip("Как запись сервера соединяется с дефолтным набором.")]
        private BannerMergeMode mode;

        [SerializeField, Tooltip("Дефолтный набор: показывается без записи и при отказе набору; порядок — порядок пресета.")]
        private BannerPresetEntry[] banners = new BannerPresetEntry[0];

        [SerializeReference, Tooltip("Читатель картинок записи: превращает значение поля картинки в байты.")]
        private BannerImageReader imageReader = new Base64BannerImageReader();

        /// <summary>Ключ записи ResourceSync; пусто — запись не используется.</summary>
        internal string ResourceKey => resourceKey;

        /// <summary>
        /// Ключ провайдера файлов ResourceSync; пусто при заданном ключе записи — синхронизация выключена.
        /// </summary>
        internal string FileResourceKey => fileResourceKey;

        /// <summary>
        /// Ключ записи задан, а ключ провайдера файлов пуст (П3): синхронизация выключена. Единое правило для
        /// самопроверки и запуска синхронизации.
        /// </summary>
        internal bool IsFileKeyMissing => !string.IsNullOrEmpty(resourceKey) && string.IsNullOrEmpty(fileResourceKey);

        /// <summary>Режим слияния записи с дефолтным набором.</summary>
        internal BannerMergeMode Mode => mode;

        /// <summary>Дефолтный набор в порядке пресета.</summary>
        internal IReadOnlyList<BannerPresetEntry> Banners => banners;

        /// <summary>Читатель картинок записи.</summary>
        internal BannerImageReader ImageReader => imageReader;
    }
}
