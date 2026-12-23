using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Vortex.Sdk.OnlineShopSystem.Model;
using Vortex.Sdk.OnlineShopSystem.Model.Enums;
using Vortex.Sdk.OnlineShopSystem.Providers;
#if UNITY_EDITOR
using Vortex.Unity.DataTestsSystem.SelfCheck;
#endif
#if USING_STEAM
using Steamworks;
using Vortex.Steam.SteamConnectionSystem;
#endif

namespace Vortex.Steam.SteamExtensions.OnlineShop
{
    /// <summary>
    /// Площадка Steam: дополнения (DLC) игры. Сообщает, какие из них есть у игрока. Id товара на площадке — AppID
    /// дополнения.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Дополнение есть, когда оно куплено и установлено: Steam отвечает на оба вопроса сразу. Удалённое игроком
    /// считается отсутствующим, после установки право вернётся при следующей сверке.</item>
    /// <item>Из игры не продаёт: цену дополнения Steam игре не сообщает, а без цены товар не продаётся. Покупают
    /// дополнение на его странице в Steam.</item>
    /// <item>Товар дополнения — только <see cref="GoodsKind.Permanent"/>: израсходовать дополнение нельзя.</item>
    /// <item>Класс компилируется и без Steam (<c>USING_STEAM</c>), иначе ассет настроек потерял бы провайдера. Готовым он
    /// тогда не становится, и права не меняются.</item>
    /// </list>
    /// </remarks>
    [Serializable]
    public sealed class SteamDlcProvider : OnlineShopProvider
    {
        private const string LogTag = "[OnlineShop][Steam]";

        /// <inheritdoc/>
        public override bool IsReady =>
#if USING_STEAM
            SteamBus.IsInitialized;
#else
            false;
#endif

        /// <inheritdoc/>
        public override UniTask WaitReadyAsync(CancellationToken token)
        {
#if !USING_STEAM
            Debug.LogWarning($"{LogTag} Steam в этом издании выключен (SdkSettings): наличие дополнений не проверяется.");
#endif
            return UniTask.WaitUntil(() => IsReady, cancellationToken: token);
        }

        /// <inheritdoc/>
        public override UniTask<PaymentResult> PayAsync(string itemGuid, CancellationToken stopWaiting) =>
            UniTask.FromResult(PaymentResult.Refused(PaymentRefuseReason.ItemUnavailable));

        /// <inheritdoc/>
        public override UniTask<ProviderAnswer<PaidRecord>> GetPaidAsync(CancellationToken token)
        {
#if USING_STEAM
            if (IsReady)
                return UniTask.FromResult(CollectInstalled());
#endif
            return UniTask.FromResult(ProviderAnswer<PaidRecord>.NoAnswer);
        }

        /// <inheritdoc/>
        public override UniTask ConfirmDeliveryAsync(string paymentId, GoodsKind kind, CancellationToken token)
        {
            switch (kind)
            {
                case GoodsKind.Permanent:
                    break;
                case GoodsKind.Consumable:
                    Debug.LogError($"{LogTag} Дополнение «{paymentId}» настроено как расходник, а израсходовать его нельзя: " +
                                   "получить его удастся только один раз. Нужен постоянный товар.");
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), kind, "Неизвестный вид товара.");
            }

            return UniTask.CompletedTask;
        }

        /// <inheritdoc/>
        public override UniTask<ProviderAnswer<GoodsPrice>> GetPricesAsync(CancellationToken token)
        {
            Debug.Log($"{LogTag} Цен дополнений Steam игре не сообщает: купить их можно только на странице в Steam.");
            return UniTask.FromResult(ProviderAnswer<GoodsPrice>.Received(new GoodsPrice[0]));
        }

        /// <summary>
        /// AppID из таблицы. Запись должна совпадать с числом буквально: по ней же опознаётся платёж
        /// </summary>
        private static bool TryGetAppId(string platformId, out uint appId) =>
            uint.TryParse(platformId, NumberStyles.None, CultureInfo.InvariantCulture, out appId) && appId != 0 &&
            ToPaymentId(appId) == platformId;

        // Id платежа Steam не даёт. AppID не меняется и не зависит от таблицы товаров
        private static string ToPaymentId(uint appId) => appId.ToString(CultureInfo.InvariantCulture);

#if USING_STEAM
        /// <summary>Наибольшая длина названия дополнения; само название не нужно</summary>
        private const int NameLimit = 128;

        private ProviderAnswer<PaidRecord> CollectInstalled()
        {
            var appIds = new HashSet<uint>();
            foreach (var entry in GetGoods())
            {
                // Без этого товара список неполон: по нему отозвалось бы право купившего
                if (!TryGetAppId(entry.PlatformId, out var appId))
                {
                    Debug.LogError($"{LogTag} «{entry.PlatformId}» — не AppID дополнения. Наличие дополнений не " +
                                   "проверяется, пока таблица не исправлена.");
                    return ProviderAnswer<PaidRecord>.NoAnswer;
                }

                appIds.Add(appId);
            }

            // Остальные дополнения игры: по ним узнаются покупки с прежним id товара. Список Steam бывает неполным,
            // поэтому таблица проверяется отдельно от него
            var count = SteamApps.GetDLCCount();
            for (var i = 0; i < count; i++)
                if (SteamApps.BGetDLCDataByIndex(i, out var dlc, out _, out _, NameLimit))
                    appIds.Add(dlc.m_AppId);

            var records = new List<PaidRecord>();
            foreach (var appId in appIds)
            {
                if (!SteamApps.BIsDlcInstalled(new AppId_t(appId)))
                    continue;

                var paymentId = ToPaymentId(appId);
                var itemGuid = FindItemGuid(paymentId);
                records.Add(itemGuid == null
                    ? PaidRecord.Unrecognized(paymentId)
                    : PaidRecord.Recognized(paymentId, itemGuid));
            }

            return ProviderAnswer<PaidRecord>.Received(records);
        }
#endif

#if UNITY_EDITOR
        /// <summary>Самопроверка таблицы: id товара — AppID дополнения</summary>
        public override IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>(base.SelfCheck());
            foreach (var entry in GetGoods())
                if (!TryGetAppId(entry.PlatformId, out _))
                    issues.Add(new SelfCheckIssue($"{nameof(entry.PlatformId)}[{entry.PlatformId}]",
                        SelfCheckIssueKind.Error, $"«{entry.PlatformId}» — не AppID дополнения Steam: нужно только число."));
            return issues;
        }
#endif
    }
}
