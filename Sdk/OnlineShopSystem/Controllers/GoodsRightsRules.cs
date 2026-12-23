using System;
using System.Collections.Generic;
using Vortex.Sdk.OnlineShopSystem.Model;
using Vortex.Sdk.OnlineShopSystem.Model.Enums;

namespace Vortex.Sdk.OnlineShopSystem.Controllers
{
    /// <summary>
    /// Правила прав: есть ли постоянный товар у игрока, сколько применений товара доступно и когда право отзывается.
    /// Только считает: ничего не меняет и не хранит.
    /// </summary>
    internal static class GoodsRightsRules
    {
        /// <summary>
        /// Есть ли товар у игрока. Проверки — по порядку, до первого ответа: доступность из ассета, в редакторе — его же
        /// настройка владения, затем оплата
        /// </summary>
        /// <param name="goods">Постоянный товар</param>
        /// <param name="rights">Права</param>
        /// <exception cref="ArgumentOutOfRangeException">Доступность вне перечисления</exception>
        internal static bool IsOwned(PermanentsGoods goods, GoodsRightsData rights)
        {
            switch (goods.OverrideMode)
            {
                case GoodsOverride.AlwaysOwned:
                    return true;
                case GoodsOverride.AlwaysDenied:
                    return false;
                case GoodsOverride.None:
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(goods), goods.OverrideMode, "Неизвестная доступность.");
            }

#if UNITY_EDITOR
            if (goods.EditorOwned)
                return true;
#endif
            return GetPaymentsCount(goods.Guid, rights) > 0;
        }

        /// <summary>
        /// Сколько применений доступно: потолок без записанных и ещё не записанных сейвом. Не меньше 0: потолок могли
        /// снизить, а право — отозвать
        /// </summary>
        /// <param name="goods">Товар каталога</param>
        /// <param name="rights">Права</param>
        /// <param name="unsaved">Применения до записи сейвом</param>
        /// <returns>0 — и у товара без компонентов: получать нечего</returns>
        internal static int GetAvailableCount(OnlineGoods goods, GoodsRightsData rights, UnsavedUses unsaved)
        {
            if (goods.Components.Count == 0)
                return 0;

            rights.UsedCounts.TryGetValue(goods.Guid, out var used);
            unsaved.Applied.TryGetValue(goods.Guid, out var applied);
            return Math.Max(0, GetUsesLimit(goods, rights) - used - applied);
        }

        /// <summary>
        /// Отзывает ли полученный список право на товар: товар постоянный, площадка его знает, а в списке нет ни самого
        /// товара, ни одного его принятого платежа
        /// </summary>
        /// <param name="goods">Товар каталога</param>
        /// <param name="isOnPlatform">Площадка знает товар</param>
        /// <param name="records">
        /// Весь список, вместе с непринятыми и неопознанными записями: сомнение права не отнимает
        /// </param>
        /// <param name="rights">Права</param>
        internal static bool IsRevoked(OnlineGoods goods, bool isOnPlatform, IReadOnlyList<PaidRecord> records,
            GoodsRightsData rights)
        {
            if (goods.Kind != GoodsKind.Permanent || !isOnPlatform)
                return false;

            rights.Payments.TryGetValue(goods.Guid, out var payments);
            foreach (var record in records)
                if (record.ItemGuid == goods.Guid || payments != null && payments.Contains(record.PaymentId))
                    return false;

            return true;
        }

        /// <summary>Есть ли права среди модулей, о которых сообщило глобальное хранилище</summary>
        /// <param name="modules">Модули из события хранилища</param>
        internal static bool AreAmong(IReadOnlyList<Type> modules)
        {
            foreach (var module in modules)
                if (module == typeof(GoodsRightsData))
                    return true;

            return false;
        }

        private static int GetUsesLimit(OnlineGoods goods, GoodsRightsData rights) => goods switch
        {
            PermanentsGoods permanent => IsOwned(permanent, rights) ? permanent.UsesLimit : 0,
            ConsumeGoods => GetPaymentsCount(goods.Guid, rights),
            _ => throw new ArgumentOutOfRangeException(nameof(goods), goods.GetType(), "Вид товара без потолка.")
        };

        private static int GetPaymentsCount(string itemGuid, GoodsRightsData rights) =>
            rights.Payments.TryGetValue(itemGuid, out var payments) ? payments.Count : 0;
    }
}
