using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Sdk.OnlineShopSystem.Providers;
using Vortex.Unity.CoreAssetsSystem;

namespace Vortex.Sdk.OnlineShopSystem.Presets
{
    /// <summary>
    /// Настройки модуля: какой провайдер работает в издании и какой заменяет его в редакторе. С каким работать сейчас,
    /// отвечает <see cref="ActiveProvider"/>.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Экземпляр один, создаёт его CoreAssets (<see cref="ICoreAsset"/>) по пути <see cref="ResourcePath"/>.</item>
    /// <item>Издание получает свой вариант подменой файла через <c>AssetSwapSystem</c>. Варианты — копии ассета, хранить
    /// их вне папок <c>Resources</c>: найдя такой тип в любой из них, CoreAssets не создаст основной ассет.</item>
    /// <item>Утраченный класс провайдера читается так же, как незаданный, — <c>null</c>.</item>
    /// </list>
    /// </remarks>
    internal sealed partial class OnlineShopSettings : ScriptableObject, ICoreAsset
    {
        /// <summary>
        /// Путь для <c>Resources.Load</c>. Совпадает с местом, куда CoreAssets создаёт ассет: <c>Settings/</c> + имя типа.
        /// </summary>
        internal const string ResourcePath = "Settings/" + nameof(OnlineShopSettings);

        [InfoBox("Площадка этого издания. Пусто — в сборке покупок за деньги нет.")]
        [SerializeReference]
        private OnlineShopProvider provider;

        /// <summary>
        /// Провайдер, с которым работает модуль: в редакторе — тестовый, если задан, иначе провайдер издания; <c>null</c> —
        /// покупок за деньги нет, это не ошибка
        /// </summary>
        internal OnlineShopProvider ActiveProvider =>
#if UNITY_EDITOR
            testProvider ?? provider;
#else
            provider;
#endif
    }
}
