using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Vortex.Core.SaveSystem.Bus;
using Vortex.Sdk.OnlineShopSystem.Bus;
using Vortex.Sdk.OnlineShopSystem.Model;
using Vortex.Sdk.OnlineShopSystem.Model.Enums;
using Vortex.Sdk.OnlineShopSystem.Providers;

namespace Vortex.Sdk.OnlineShopSystem.Controllers
{
    /// <summary>
    /// Сверка прав со списком оплаченного: запрос списка → приём и отзыв → запись → подтверждения. Проходы идут строго
    /// по одному.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>По одному — потому что старый список, обработанный после нового, отозвал бы только что купленное.</item>
    /// <item>Права меняются одним куском, без <c>await</c>, и фиксируются всегда, даже если нового нет: так дописывается
    /// то, что прошлый раз не записалось.</item>
    /// <item>Подтверждается только записанное, поэтому подтверждения идут после записи, в фоне: ни следующий проход, ни
    /// итог покупки их не ждут.</item>
    /// <item>О правах не сообщает: изменение объявляет <see cref="IReceiveController"/>.</item>
    /// </list>
    /// </remarks>
    internal sealed class PaidListSync
    {
        private const string LogTag = "[OnlineShop]";

        /// <summary>
        /// Сколько ждать попытки записи, сек. Обычно она в том же кадре; предел нужен, если её оборвал чужой подписчик
        /// хранилища
        /// </summary>
        private const double WriteLimit = 1.0;

        private readonly OnlineShopProvider _provider;
        private readonly ProviderCalls _calls;
        private readonly HashSet<string> _confirming = new();

        /// <param name="provider">Провайдер: чьи товары есть в таблице</param>
        /// <param name="calls">Вызовы этого провайдера</param>
        internal PaidListSync(OnlineShopProvider provider, ProviderCalls calls)
        {
            _provider = provider;
            _calls = calls;
        }

        /// <summary>Проход идёт</summary>
        internal bool IsRunning { get; private set; }

        /// <summary>В этом запуске список уже получен, и права по нему изменены без сбоя</summary>
        internal bool IsApplied { get; private set; }

        /// <summary>Дождаться конца идущего прохода. Если проход не идёт, заканчивает сразу</summary>
        internal async UniTask WaitIdleAsync()
        {
            while (IsRunning)
                await UniTask.NextFrame();
        }

        /// <summary>Дождаться своей очереди и сделать новый проход</summary>
        /// <returns>
        /// Полученный список; к этому времени права по нему изменены и попытка записи сделана. «Ответа нет» — права не
        /// тронуты
        /// </returns>
        internal async UniTask<ProviderAnswer<PaidRecord>> RunAsync()
        {
            while (IsRunning)
                await WaitIdleAsync();

            IsRunning = true;
            try
            {
                var answer = await _calls.GetPaidAsync();
                if (_calls.IsStopped || !answer.HasAnswer)
                    return ProviderAnswer<PaidRecord>.NoAnswer;

                var accepted = new HashSet<string>();
                try
                {
                    Apply(answer.Items, accepted);
                    IsApplied = true;
                }
                catch (Exception exception)
                {
                    // Часть прав могла измениться: её всё равно надо записать и объявить
                    Debug.LogException(exception);
                }

                var isWritten = await WriteAsync();
                if (_calls.IsStopped)
                    return ProviderAnswer<PaidRecord>.NoAnswer;

                if (isWritten)
                    ConfirmAsync(answer.Items, accepted).Forget(Debug.LogException);
                else
                    Debug.LogError($"{LogTag} Права не записаны: платежи не подтверждены до следующей сверки.");
                return answer;
            }
            finally
            {
                IsRunning = false;
            }
        }

        // Сначала приём, потом отзыв: товар, купленный заново с другим id, не теряет право даже на миг
        private void Apply(IReadOnlyList<PaidRecord> records, HashSet<string> accepted)
        {
            var rights = GlobalSaveController.Get<GoodsRightsData>();
            var disputed = FindDisputed(records);
            foreach (var record in records)
            {
                if (!record.IsRecognized)
                {
                    if (rights.FindItemGuid(record.PaymentId) == null)
                        Debug.LogWarning($"{LogTag} Платёж «{record.PaymentId}» не принят: такого товара нет в таблице " +
                                         "провайдера.");
                    continue;
                }

                if (disputed.Contains(record.PaymentId))
                    continue;

                if (OnlineShopBus.Catalog.Find(record.ItemGuid) == null)
                {
                    Debug.LogError($"{LogTag} Платёж «{record.PaymentId}» не принят: товара «{record.ItemGuid}» нет в " +
                                   "каталоге.");
                    continue;
                }

                if (rights.AcceptPayment(record.ItemGuid, record.PaymentId) == PaymentAcceptance.Accepted)
                    accepted.Add(record.PaymentId);
            }

            foreach (var goods in OnlineShopBus.Catalog.Items)
                if (GoodsRightsRules.IsRevoked(goods, _provider.HasItem(goods.Guid), records, rights))
                    rights.RevokePayments(goods.Guid);
        }

        /// <summary>Id, которые в одном ответе стоят у разных товаров: чьи они, решить нельзя</summary>
        private static HashSet<string> FindDisputed(IReadOnlyList<PaidRecord> records)
        {
            var owners = new Dictionary<string, string>();
            var disputed = new HashSet<string>();
            foreach (var record in records)
            {
                if (!record.IsRecognized || owners.TryAdd(record.PaymentId, record.ItemGuid) ||
                    owners[record.PaymentId] == record.ItemGuid)
                    continue;

                disputed.Add(record.PaymentId);
                Debug.LogError($"{LogTag} Платёж «{record.PaymentId}» пришёл за два товара: " +
                               $"«{owners[record.PaymentId]}» и «{record.ItemGuid}». Не принят ни за один.");
            }

            return disputed;
        }

        /// <summary>Зафиксировать права и дождаться попытки записи</summary>
        /// <returns><c>true</c> — права записаны</returns>
        private async UniTask<bool> WriteAsync()
        {
            var isTried = false;
            var isWritten = false;
            GlobalSaveController.OnChanged += OnChanged;
            GlobalSaveController.OnWritten += OnWritten;
            try
            {
                GlobalSaveController.Commit<GoodsRightsData>();
                var end = Time.realtimeSinceStartupAsDouble + WriteLimit;
                // Хотя бы один кадр: продолжать внутри обработчика хранилища нельзя
                do
                    await UniTask.NextFrame();
                while (!isTried && !_calls.IsStopped && Time.realtimeSinceStartupAsDouble < end);
            }
            finally
            {
                GlobalSaveController.OnChanged -= OnChanged;
                GlobalSaveController.OnWritten -= OnWritten;
            }

            return isWritten;

            void OnChanged(IReadOnlyList<Type> modules) => isTried |= GoodsRightsRules.AreAmong(modules);
            void OnWritten(IReadOnlyList<Type> modules) => isWritten |= GoodsRightsRules.AreAmong(modules);
        }

        // Только что принятые — первыми: их расходники игрок может захотеть купить снова
        private async UniTask ConfirmAsync(IReadOnlyList<PaidRecord> records, HashSet<string> accepted)
        {
            foreach (var record in records)
                if (accepted.Contains(record.PaymentId))
                    await ConfirmAsync(record);

            foreach (var record in records)
                if (!accepted.Contains(record.PaymentId))
                    await ConfirmAsync(record);
        }

        // Право перечитывается перед каждым подтверждением: пока шли прежние, запись могли откатить или сбросить
        private async UniTask ConfirmAsync(PaidRecord record)
        {
            if (_calls.IsStopped || !_confirming.Add(record.PaymentId))
                return;

            try
            {
                var owner = GlobalSaveController.Get<GoodsRightsData>().FindItemGuid(record.PaymentId);
                if (owner == null)
                    return;

                var goods = OnlineShopBus.Catalog.Find(owner);
                if (goods == null)
                {
                    Debug.LogError($"{LogTag} Платёж «{record.PaymentId}» не подтверждён: товара «{owner}» больше нет в " +
                                   "каталоге.");
                    return;
                }

                await _calls.ConfirmAsync(record.PaymentId, GetKind(record, goods));
            }
            finally
            {
                _confirming.Remove(record.PaymentId);
            }
        }

        // Платёж числится за товаром одного вида, а пришёл за другой: закрыть как постоянный — ничего не израсходовать
        private static GoodsKind GetKind(PaidRecord record, OnlineGoods owner)
        {
            var listed = record.IsRecognized ? OnlineShopBus.Catalog.Find(record.ItemGuid) : owner;
            if (listed == null || listed.Kind == owner.Kind)
                return owner.Kind;

            Debug.LogError($"{LogTag} Платёж «{record.PaymentId}»: принят за «{owner.Name}», а пришёл за «{listed.Name}» " +
                           "другого вида. Закрывается как постоянный.");
            return GoodsKind.Permanent;
        }
    }
}
