#if USING_VORTEX_SHOP
using System;
using UnityEngine;
using Vortex.Core.DatabaseSystem.Model.Enums;
using Vortex.Core.UIProviderSystem.Bus;
using Vortex.Core.UIProviderSystem.Model;
using Vortex.Sdk.ShopSystem.Model.Logics;
using Vortex.Unity.DatabaseSystem.Attributes;

namespace Vortex.Sdk.ShopSystem.UIBridge
{
    /// <summary>
    /// Подтверждение покупки через UI: запоминает запрос и открывает заданный интерфейс
    /// (<see cref="UIProvider"/>). Вердикт приходит извне статикой <see cref="Resolve"/>, которую дёргает
    /// <see cref="UIConfirmationHandler"/> с кнопок открытого интерфейса. По ответу интерфейс закрывается,
    /// согласие проводит покупку.
    ///
    /// Запрос один на магазин: окно показывает последний, новый заменяет прежний. Окно, закрытое без вердикта,
    /// ничего не держит: покупка не начата, запрос заменит следующий.
    ///
    /// Публикует guid подтверждаемого товара статикой <see cref="CurrentGuid"/> — её читает
    /// <see cref="UIConfirmationHandler"/> (он же <c>IDataStorage</c> интерфейса подтверждения).
    /// </summary>
    [Serializable]
    public class UIConfirmation : ConfirmationLogic
    {
        [SerializeField, DbRecord(typeof(UserInterfaceData), RecordTypes.Singleton),
         Tooltip("Интерфейс подтверждения — открывается по запросу и закрывается по ответу.")]
        private string ui;

        // Текущий запрос: согласие и окно, в котором его ждут.
        private static Action _onConfirmed;
        private static string _window;

        /// <summary>
        /// Guid подтверждаемого сейчас товара — источник данных для <see cref="UIConfirmationHandler"/>.
        /// Null, если запроса нет или на него ответили.
        /// </summary>
        internal static string CurrentGuid { get; private set; }

        /// <summary>Появился новый запрос (<see cref="CurrentGuid"/> уже выставлен) — данным окна пора обновиться.</summary>
        internal static event Action OnRequested;

        public override void Request(string guid, int count, Action onConfirmed)
        {
            CurrentGuid = guid;
            _onConfirmed = onConfirmed;
            _window = ui;

            OnRequested?.Invoke();
            UIProvider.Open(ui);
        }

        /// <summary>
        /// Вердикт по текущему запросу: <c>true</c> — покупка проводится, <c>false</c> — не начинается.
        /// Дёргается <see cref="UIConfirmationHandler"/> с кнопок UI. Нет запроса — no-op, поэтому повторное
        /// нажатие второй покупки не даёт.
        /// </summary>
        internal static void Resolve(bool confirmed)
        {
            if (_onConfirmed == null)
                return;

            // Запрос снимается до покупки: её подписчики вправе сразу запросить следующую.
            var onConfirmed = _onConfirmed;
            _onConfirmed = null;
            UIProvider.Close(_window);
            CurrentGuid = null;

            if (confirmed)
                onConfirmed();
        }
    }
}
#endif
