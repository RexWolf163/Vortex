#if USING_VORTEX_SAVE_LOAD_WRAPPER
using System.Globalization;
using UnityEngine;
using Vortex.Core.LocalizationSystem;
using Vortex.Core.System.Abstractions;
using Vortex.Sdk.UIs.SaveLoad.Models;
using Vortex.Unity.EditorTools.Attributes;
using Vortex.Unity.LocalizationSystem;
using Vortex.Unity.SaveSystem.Presets;
using Vortex.Unity.UI.UIComponents;

namespace Vortex.Sdk.PlayTime.Views
{
    /// <summary>
    /// Время прохождения сейва в слоте списка сохранений (или на панели выбранного сейва): метаблок
    /// <see cref="SaveSettings.PlayTimeMetaKey"/> сводки сейва из <see cref="SaveSlotData"/> хранилища.
    /// <list type="bullet">
    /// <item>Данные — из <see cref="IDataStorage"/>, как у <c>SaveView</c>: на включении и на смене ссылки.</item>
    /// <item>Значение — целые секунды в инвариантной культуре; отрицательное зажимается в 0; выводится по локализованному
    /// шаблону (ключ <see cref="playTimePattern"/>): {0} — целые часы (могут быть больше 24), {1} — минуты 0..59,
    /// {2} — секунды 0..59.</item>
    /// <item>Нет данных слота, нет метаблока (старый сейв, блок выключен) или значение не целое — пустой текст.</item>
    /// </list>
    /// </summary>
    public class SaveSlotPlayTimeView : MonoBehaviour
    {
        /// <summary>
        /// Хранилище данных слота (<see cref="SaveSlotData"/>)
        /// </summary>
        [SerializeField, ClassFilter(typeof(IDataStorage)), AutoLink]
        private MonoBehaviour source;

        /// <summary>
        /// Компонент с текстом времени
        /// </summary>
        [SerializeField] private UIComponent playTimeText;

        /// <summary>
        /// Ключ локализации шаблона вывода: {0} — часы, {1} — минуты, {2} — секунды
        /// </summary>
        [SerializeField, LocalizationKey] private string playTimePattern;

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
            playTimeText.SetText(string.Empty);
        }

        private void Refresh()
        {
            var meta = Storage.GetData<SaveSlotData>()?.Summary.GetMeta(SaveSettings.PlayTimeMetaKey);
            if (!long.TryParse(meta, NumberStyles.Integer, CultureInfo.InvariantCulture, out var seconds))
            {
                playTimeText.SetText(string.Empty);
                return;
            }

            if (seconds < 0)
                seconds = 0;
            playTimeText.SetText(string.Format(CultureInfo.InvariantCulture, playTimePattern.Translate(),
                seconds / 3600, seconds / 60 % 60, seconds % 60));
        }
    }
}
#endif
