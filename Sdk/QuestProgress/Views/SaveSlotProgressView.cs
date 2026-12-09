#if USING_VORTEX_SAVE_LOAD_WRAPPER
using System;
using System.Globalization;
using UnityEngine;
using Vortex.Core.LocalizationSystem;
using Vortex.Core.System.Abstractions;
using Vortex.Sdk.UIs.SaveLoad.Models;
using Vortex.Unity.EditorTools.Attributes;
using Vortex.Unity.LocalizationSystem;
using Vortex.Unity.SaveSystem.Presets;
using Vortex.Unity.UI.UIComponents;

namespace Vortex.Sdk.QuestProgress.Views
{
    /// <summary>
    /// Прогресс прохождения сейва в слоте списка сохранений (или на панели выбранного сейва): метаблок
    /// <see cref="SaveSettings.ProgressMetaKey"/> сводки сейва из <see cref="SaveSlotData"/> хранилища.
    /// <list type="bullet">
    /// <item>Данные — из <see cref="IDataStorage"/>, как у <c>SaveView</c>: на включении и на смене ссылки.</item>
    /// <item>Значение — целое в инвариантной культуре; вне 0..100 зажимается в диапазон; выводится по локализованному
    /// шаблону (ключ <see cref="progressPattern"/>, как шаблоны имени у <c>SaveView</c>).</item>
    /// <item>Нет данных слота, нет метаблока (старый сейв, блок выключен) или значение не целое — пустой текст.</item>
    /// </list>
    /// </summary>
    public class SaveSlotProgressView : MonoBehaviour
    {
        /// <summary>
        /// Хранилище данных слота (<see cref="SaveSlotData"/>)
        /// </summary>
        [SerializeField, ClassFilter(typeof(IDataStorage)), AutoLink]
        private MonoBehaviour source;

        /// <summary>
        /// Компонент с текстом прогресса
        /// </summary>
        [SerializeField] private UIComponent progressText;

        /// <summary>
        /// Ключ локализации шаблона вывода, {0} — прогресс 0..100
        /// </summary>
        [SerializeField, LocalizationKey] private string progressPattern;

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
            progressText.SetText(string.Empty);
        }

        private void Refresh()
        {
            var meta = Storage.GetData<SaveSlotData>()?.Summary.GetMeta(SaveSettings.ProgressMetaKey);
            progressText.SetText(TryParse(meta, out var progress)
                ? string.Format(CultureInfo.InvariantCulture, progressPattern.Translate(), progress)
                : string.Empty);
        }

        /// <summary>Значение метаблока → прогресс 0..100; не целое или пусто — false.</summary>
        private static bool TryParse(string meta, out int progress)
        {
            if (!int.TryParse(meta, NumberStyles.Integer, CultureInfo.InvariantCulture, out progress))
                return false;
            progress = Math.Clamp(progress, 0, 100);
            return true;
        }
    }
}
#endif
