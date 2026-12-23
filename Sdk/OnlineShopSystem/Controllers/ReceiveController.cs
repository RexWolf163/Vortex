using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEngine;
using Vortex.Core.SaveSystem.Bus;
using Vortex.Sdk.Core.GameCore;
using Vortex.Sdk.OnlineShopSystem.Bus;
using Vortex.Sdk.OnlineShopSystem.Model;

namespace Vortex.Sdk.OnlineShopSystem.Controllers
{
    /// <summary>
    /// Права и применения: владение, доступное к получению, получение (<c>ReceiveController.Receive.cs</c>), перенос
    /// применений в счётчик по записи сейва. Единственный, кто объявляет изменение прав и доступного.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>О приёме и отзыве платежей узнаёт из глобального хранилища: сравнивает набор платежей с прежним. Поэтому
    /// откат и сброс хранилища объявляются так же, как покупка.</item>
    /// <item>Незаписанное сейвом забывается, когда начинается новая игра или загрузка. Выход из игры его не трогает: сейв,
    /// поставленный в очередь до выхода, ещё запишет эту игру.</item>
    /// <item>Работает и при закрытии приложения: последний сейв может записаться уже после его начала.</item>
    /// </list>
    /// </remarks>
    internal sealed partial class ReceiveController : IReceiveController
    {
        private const string LogTag = "[OnlineShop]";

        private static readonly IReadOnlyList<AvailableGoods> Nothing =
            new ReadOnlyCollection<AvailableGoods>(new AvailableGoods[0]);

        private readonly UnsavedUses _unsaved = new();

        private readonly AnnouncedPayments _announcedPayments = new();

        private IReadOnlyList<AvailableGoods> _available;

        /// <inheritdoc/>
        public IReadOnlyList<AvailableGoods> Available =>
            OnlineShopBus.IsReady ? _available ??= CollectAvailable() : Nothing;

        private static GoodsRightsData Rights => GlobalSaveController.Get<GoodsRightsData>();

        /// <summary>Запустить при готовом модуле: подписки, первый расчёт, отметка прав и доступного</summary>
        internal void Start()
        {
            GlobalSaveController.OnChanged += OnStorageChanged;
            SaveController.OnSaveStart += OnSaveStart;
            SaveController.OnSaved += OnSaved;
            GameController.OnGameStateChanged += OnGameStateChanged;

            foreach (var itemGuid in Rights.Payments.Keys)
                if (OnlineShopBus.Catalog.Find(itemGuid) == null)
                    Debug.LogError($"{LogTag} Право на товар «{itemGuid}», которого нет в каталоге: хранится, но получить " +
                                   "по нему нечего.");

            _announcedPayments.Update(Rights.Payments);
            _available = CollectAvailable();
            OnlineShopBus.MarkRightsChanged();
            OnlineShopBus.MarkAvailableChanged();
        }

        /// <inheritdoc/>
        public bool IsOwned(string itemGuid)
        {
            if (!OnlineShopBus.IsReady)
                return false;

            var goods = OnlineShopBus.Catalog.Find(itemGuid);
            if (goods is PermanentsGoods permanent)
                return GoodsRightsRules.IsOwned(permanent, Rights);

            Debug.LogError(goods == null
                ? $"{LogTag} Вопрос о владении: товара «{itemGuid}» нет в каталоге."
                : $"{LogTag} Вопрос о владении: «{goods.Name}» — расходник, у него есть только доступное к получению.");
            return false;
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            GlobalSaveController.OnChanged -= OnStorageChanged;
            SaveController.OnSaveStart -= OnSaveStart;
            SaveController.OnSaved -= OnSaved;
            GameController.OnGameStateChanged -= OnGameStateChanged;
        }

        private void OnStorageChanged(IReadOnlyList<Type> modules)
        {
            if (!GoodsRightsRules.AreAmong(modules))
                return;

            if (!_announcedPayments.Update(Rights.Payments))
            {
                RefreshAvailable();
                return;
            }

            _available = CollectAvailable();
            OnlineShopBus.MarkRightsChanged();
            OnlineShopBus.MarkAvailableChanged();
        }

        private void OnSaveStart() => _unsaved.SnapshotForSave();

        // Доступное не меняется: применения переходят из незаписанных в счётчик
        private void OnSaved(string saveGuid)
        {
            if (!GlobalSaveController.IsInit)
                return;

            var saved = _unsaved.TakeSaved();
            if (saved.Count == 0)
                return;

            Rights.AddUses(saved);
            GlobalSaveController.Commit<GoodsRightsData>();
        }

        private void OnGameStateChanged()
        {
            if (GameController.GetState() != GameStates.Loading)
                return;

            _unsaved.Forget();
            _isSessionReplaced = true;
            RefreshAvailable();
        }

        /// <summary>Пересчитать доступное; изменилось — отметить</summary>
        private void RefreshAvailable()
        {
            var next = CollectAvailable();
            if (IsSame(_available, next))
                return;

            _available = next;
            OnlineShopBus.MarkAvailableChanged();
        }

        // Товар с ошибкой настройки не входит: выдать его нельзя
        private IReadOnlyList<AvailableGoods> CollectAvailable()
        {
            var rights = Rights;
            var result = new List<AvailableGoods>();
            foreach (var goods in OnlineShopBus.Catalog.Items)
            {
                if (OnlineShopBus.Catalog.IsBroken(goods.Guid))
                    continue;

                var count = GoodsRightsRules.GetAvailableCount(goods, rights, _unsaved);
                if (count > 0)
                    result.Add(new AvailableGoods(goods.Guid, count));
            }

            return new ReadOnlyCollection<AvailableGoods>(result);
        }

        private static bool IsSame(IReadOnlyList<AvailableGoods> left, IReadOnlyList<AvailableGoods> right)
        {
            if (left == null || left.Count != right.Count)
                return false;

            for (var i = 0; i < left.Count; i++)
                if (left[i].ItemGuid != right[i].ItemGuid || left[i].Count != right[i].Count)
                    return false;

            return true;
        }
    }
}
