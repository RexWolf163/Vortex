using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Unity.CoreAssetsSystem;
using Vortex.Unity.EditorTools.Attributes;

namespace Vortex.Sdk.GallerySystem.View.Config
{
    /// <summary>
    /// Настройки галереи уровня сборки. Единственный экземпляр лежит в <c>Assets/Resources/Settings/</c> и
    /// создаётся автоматически (<see cref="ICoreAsset"/>: <c>Tools → Vortex → Debug → Check Core Assets</c>).
    /// Редакции сборки (модераторская, премиум) получают свой вариант ассета подменой файла через
    /// <c>AssetSwapSystem</c> перед сборкой.
    ///
    /// <see cref="OpenGallery"/> — все карточки во всех <see cref="GalleryView"/> показываются открытыми,
    /// независимо от отметок <c>RecordMarksSystem</c>. Подмена только при чтении: отметки не пишутся,
    /// сборка с выключенным тогглом снова видит замки по сохранённым отметкам.
    /// </summary>
    [CreateAssetMenu(fileName = "GallerySettings", menuName = "Vortex/Settings/Gallery")]
    public class GallerySettings : ScriptableObject, ICoreAsset
    {
        /// <summary>Путь для <c>Resources.Load</c> — каноничное место ассетов <see cref="ICoreAsset"/>.</summary>
        internal const string ResourcePath = "Settings/GallerySettings";

        [SerializeField, ToggleButton(isSingleButton: true), LabelText("Открыть галерею"),
         Tooltip("Все карточки галереи показываются открытыми, независимо от отметок. В сохранения ничего " +
                 "не пишется. Для модераторских и премиум сборок — вариант ассета через AssetSwap.")]
        private bool openGallery;

        /// <summary>Галерея открыта целиком: замки карточек не учитываются.</summary>
        public bool OpenGallery => openGallery;
    }
}
