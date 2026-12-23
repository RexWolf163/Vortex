using System;
using System.Globalization;
using UnityEngine;
using Vortex.Core.SaveSystem.Bus;
using Vortex.Core.System.Abstractions;
using Vortex.Sdk.UIs.SaveLoad.Models;
using Vortex.Unity.LocalizationSystem;
using Vortex.Unity.UI.TweenerSystem;
using Vortex.Unity.UI.UIComponents;

namespace Vortex.Sdk.UIs.SaveLoad.Views
{
    /// <summary>
    /// Всплывашка с информацией о новом сейве.
    /// <list type="bullet">
    /// <item>На <see cref="SaveController.OnSaved"/> прогоняет твинеры (Back→Forward) и выводит имя и время
    /// записанного сейва. Запись не удалась — всплывашки нет.</item>
    /// <item>Сама — хранилище <see cref="IDataStorage"/>: отдаёт <see cref="SaveSlotData"/> этого сейва, поэтому к ней
    /// цепляются те же вьюшки, что к слоту списка (метаблоки сводки: имя, прогресс, время игры). Смена сейва —
    /// <see cref="OnUpdateLink"/>.</item>
    /// <item>До первого сохранения с включения и после выключения данных нет (<c>GetData</c> — null).</item>
    /// </list>
    /// </summary>
    public class SaveCompleteView : MonoBehaviour, IDataStorage
    {
        [SerializeField] private TweenerHub[] tweeners;

        [SerializeField] private UIComponent componentName;
        [SerializeField] private UIComponent componentTimestamp;

        [SerializeField] private string timestampPattern = "dd/MM/yyyy ' | ' HH:mm";
        [SerializeField, LocalizationKey] private string autoSavePattern;

        [SerializeField, LocalizationKey] private string manualSavePattern;

        /// <summary>
        /// Сейв, о котором сообщает всплывашка; null — данных нет
        /// </summary>
        private SaveSlotData _slot;

        public event Action OnUpdateLink;

        /// <summary>
        /// Данные сейва всплывашки: <see cref="SaveSlotData"/>; другого типа — null
        /// </summary>
        public T GetData<T>() where T : class => _slot as T;

        private void OnEnable()
        {
            SaveController.OnSaved += Refresh;
            foreach (var tweener in tweeners)
                tweener.Back(true);
        }

        private void OnDisable()
        {
            SaveController.OnSaved -= Refresh;
            SetSlot(null);
        }

        private void Refresh(string guid)
        {
            foreach (var tweener in tweeners)
            {
                tweener.Back(true);
                tweener.Forward();
            }

            if (!SaveController.TryGetSummary(guid, out var summary))
                return;
            SaveController.ReleaseSummaries();

            SetSlot(new SaveSlotData(guid, summary));
            componentName?.SetText(summary.GetDisplayName(autoSavePattern, manualSavePattern));
            componentTimestamp?.SetText(summary.Date.ToLocalTime().ToString(timestampPattern, CultureInfo.InvariantCulture));
        }

        /// <summary>
        /// Сменить сейв хранилища: прежние данные освобождаются (превью уничтожается), подписчики оповещаются
        /// </summary>
        private void SetSlot(SaveSlotData slot)
        {
            if (_slot == null && slot == null)
                return;
            _slot?.Dispose();
            _slot = slot;
            OnUpdateLink?.Invoke();
        }
    }
}
