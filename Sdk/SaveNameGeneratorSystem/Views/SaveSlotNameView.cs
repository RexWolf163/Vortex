#if USING_VORTEX_SAVE_LOAD_WRAPPER
using UnityEngine;
using Vortex.Core.System.Abstractions;
using Vortex.Sdk.UIs.SaveLoad.Models;
using Vortex.Unity.EditorTools.Attributes;
using Vortex.Unity.UI.UIComponents;

namespace Vortex.Sdk.SaveNameGeneratorSystem.Views
{
    /// <summary>
    /// Имя сейва в слоте списка сохранений (или на панели выбранного сейва): метаблок
    /// <see cref="SaveNameGenerator.MetaKey"/> сводки сейва из <see cref="SaveSlotData"/> хранилища.
    /// <list type="bullet">
    /// <item>Данные — из <see cref="IDataStorage"/>, как у <c>SaveView</c>: на включении и на смене ссылки.</item>
    /// <item>Значение выводится как есть.</item>
    /// <item>Нет данных слота, нет метаблока (сейв записан без генератора) или нет ассета настроек — пустой текст.</item>
    /// </list>
    /// </summary>
    public class SaveSlotNameView : MonoBehaviour
    {
        /// <summary>
        /// Хранилище данных слота (<see cref="SaveSlotData"/>)
        /// </summary>
        [SerializeField, ClassFilter(typeof(IDataStorage)), AutoLink]
        private MonoBehaviour source;

        /// <summary>
        /// Компонент с текстом имени
        /// </summary>
        [SerializeField] private UIComponent nameText;

        private IDataStorage _storage;
        private IDataStorage Storage => _storage ??= source as IDataStorage;

        private void OnEnable()
        {
            Storage.OnUpdateLink += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            Storage.OnUpdateLink -= Refresh;
            nameText.SetText(string.Empty);
        }

        private void Refresh()
        {
            var data = Storage.GetData<SaveSlotData>();
            var name = data != null ? SaveNameGenerator.GetName(data.Summary) : null;
            nameText.SetText(name ?? string.Empty);
        }
    }
}
#endif
