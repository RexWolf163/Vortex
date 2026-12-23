using UnityEngine;
using Vortex.Sdk.OnlineShopSystem.Model.Enums;
using Vortex.Unity.EditorTools.Attributes;

namespace Vortex.Sdk.OnlineShopSystem.Model
{
    /// <summary>
    /// Постоянный товар: покупается один раз и навсегда. Компоненты (<see cref="OnlineGoods.Components"/>) — непостоянная
    /// часть, которую владелец получает не больше <see cref="UsesLimit"/> раз. Доступность можно задать настройкой, без
    /// оплаты.
    /// </summary>
    /// <remarks>
    /// Есть ли товар у игрока, по настройке не решать: ответ один, <c>OnlineShopBus.IsOwned</c>. Настройка — только первая
    /// его часть.
    /// </remarks>
    [CreateAssetMenu(fileName = nameof(PermanentsGoods), menuName = "Vortex/Online Shop/Permanent Goods")]
    public sealed partial class PermanentsGoods : OnlineGoods
    {
        [SerializeField, Min(1)]
        [Tooltip("Сколько всего раз владелец товара может получить его компоненты. Само владение не ограничено.")]
        private int usesLimit = 1;

        /// <summary>
        /// Потолок применений: сколько всего раз владелец может получить компоненты товара. Меньше 1 — ошибка настройки;
        /// товар значение не исправляет.
        /// </summary>
        public int UsesLimit => usesLimit;

        [SerializeField, ToggleButton]
        [Tooltip("Доступность товара в этом издании. Действует везде, включая сборку, и сильнее оплаты.")]
        private GoodsOverride overrideMode = GoodsOverride.None;

        /// <summary>Доступность, заданная настройкой; сильнее оплаты</summary>
        internal GoodsOverride OverrideMode => overrideMode;

        /// <inheritdoc/>
        public override GoodsKind Kind => GoodsKind.Permanent;
    }
}
