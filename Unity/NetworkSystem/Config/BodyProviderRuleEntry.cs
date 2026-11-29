using System;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Core.MaskSystem;
using Vortex.Core.NetworkSystem.Config;
using Vortex.Core.NetworkSystem.Providers;

namespace Vortex.Unity.NetworkSystem.Config
{
    /// <summary>
    /// Правило выбора провайдера тела в ассете настроек связи: маска адреса и провайдер тела.
    /// Отдаёт правило в виде данных ядра.
    /// </summary>
    [Serializable, HideReferenceObjectPicker]
    internal sealed class BodyProviderRuleEntry
    {
        [SerializeReference, Tooltip("Маска адреса. Вид маски выбирается в поле; проверка строки — в самой маске.")]
        private Mask mask;

        [SerializeReference, Tooltip("Провайдер тела, применяемый при совпадении маски.")]
        private BodyProvider provider;

        /// <summary>Собрать правило ядра из маски и провайдера этого элемента.</summary>
        internal BodyProviderRule ToRule() => new(mask, provider);
    }
}
