using System;
using UnityEngine;
using Vortex.Unity.EditorTools.Attributes;
#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.Sdk.OnlineShopSystem.Presets;
#endif

namespace Vortex.Sdk.OnlineShopSystem.Model
{
    /// <summary>
    /// Строка таблицы провайдера: товар и его id на площадке. Товара нет в таблице — в этом издании он не продаётся.
    /// </summary>
    /// <remarks>
    /// Id товара, который уже продавался, не менять и строку не удалять: по ней опознаются прежние платежи.
    /// </remarks>
    [Serializable]
    public sealed class GoodsPlatformEntry
    {
        [SerializeField, ValueSelector("$GetGoods")]
        private string itemGuid;

        [SerializeField]
        [Tooltip("Id товара на площадке. У товара, который уже продавался, не менять, строку не удалять: купившие " +
                 "потеряют права или не смогут их восстановить.")]
        private string platformId;

        /// <summary>Guid товара каталога</summary>
        public string ItemGuid => itemGuid;

        /// <summary>Id товара на площадке</summary>
        public string PlatformId => platformId;

#if UNITY_EDITOR
        private static Dictionary<string, string> GetGoods() => OnlineGoodsFinder.GetOptions();
#endif
    }
}
