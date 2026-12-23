using UnityEngine;
using Vortex.Sdk.OnlineShopSystem.Model.Enums;

namespace Vortex.Sdk.OnlineShopSystem.Model
{
    /// <summary>
    /// Расходник: покупается сколько угодно раз, каждая покупка даёт получить его компоненты один раз. Своих данных нет:
    /// потолок применений — число принятых платежей.
    /// </summary>
    [CreateAssetMenu(fileName = nameof(ConsumeGoods), menuName = "Vortex/Online Shop/Consumable Goods")]
    public sealed class ConsumeGoods : OnlineGoods
    {
        /// <inheritdoc/>
        public override GoodsKind Kind => GoodsKind.Consumable;
    }
}
