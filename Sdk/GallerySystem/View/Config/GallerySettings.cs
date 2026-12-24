using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Unity.CoreAssetsSystem;
using Vortex.Unity.EditorTools.Attributes;
#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.Unity.DataTestsSystem.SelfCheck;
#endif

namespace Vortex.Sdk.GallerySystem.View.Config
{
    /// <summary>
    /// Настройка сборки комплекта <c>GallerySystem</c> — режим «вся галерея открыта»: все карточки во всех галереях
    /// комплекта считаются открытыми, метки не читаются.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Единственный экземпляр лежит в <c>Assets/Resources/Settings/GallerySettings.asset</c>. Его создаёт
    /// CoreAssets (<see cref="ICoreAsset"/>): автоматически при каждой перезагрузке домена, если автосоздание включено в
    /// настройках CoreAssets, иначе вручную — <c>Tools → Vortex → Debug → Check Core Assets</c>.
    /// </para>
    /// <para>
    /// Режим меток не пишет: сборка с выключенным переключателем снова видит замки по сохранённым меткам.
    /// </para>
    /// <para>
    /// Модераторские и премиум сборки получают свой вариант ассета подменой файла через <c>AssetSwapSystem</c>.
    /// Варианты хранить вне папок <c>Resources</c>: найдя такой тип в любой из них, CoreAssets не создаст основной ассет.
    /// </para>
    /// <para>
    /// Тип только хранит значение. Ассет читает виджет галереи — при каждой сборке сетки; если ассета нет, виджет
    /// предупреждает и работает по меткам. Показ закрытой карточки блокирует плитка галереи по готовому признаку
    /// «закрыта», который ей передаёт виджет.
    /// </para>
    /// </remarks>
    [CreateAssetMenu(fileName = nameof(GallerySettings), menuName = "Vortex/Settings/Gallery")]
    internal sealed class GallerySettings : ScriptableObject, ICoreAsset
#if UNITY_EDITOR
        , ISelfCheck
#endif
    {
#if UNITY_EDITOR
        /// <summary>Самопроверка для Data Tests: ассет в папках <c>Resources</c> должен быть один.</summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck() => SelfCheckResourcesDuplicates.Check(this);
#endif

        /// <summary>
        /// Путь для <c>Resources.Load</c>. Совпадает с местом, куда CoreAssets создаёт ассет: <c>Settings/</c> + имя типа.
        /// </summary>
        internal const string ResourcePath = "Settings/" + nameof(GallerySettings);

        [SerializeField, ToggleButton(isSingleButton: true), LabelText("Открыть галерею"),
         Tooltip("Все карточки во всех галереях GallerySystem показываются открытыми, независимо от меток. " +
                 "В сохранения ничего не пишется. Для модераторских и премиум сборок — вариант ассета через AssetSwap.")]
        private bool allCardsOpen;

        /// <summary>
        /// Все карточки считаются открытыми, метки не читаются. По умолчанию выключено.
        /// </summary>
        internal bool AllCardsOpen => allCardsOpen;
    }
}
