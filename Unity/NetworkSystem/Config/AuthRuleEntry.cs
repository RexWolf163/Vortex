using System;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Core.MaskSystem;
using Vortex.Core.NetworkSystem.Config;
using Vortex.Core.NetworkSystem.Providers;

namespace Vortex.Unity.NetworkSystem.Config
{
    /// <summary>
    /// Правило авторизации в ассете настроек связи: маска адреса и провайдер авторизации.
    /// Отдаёт правило в виде данных ядра.
    /// </summary>
    [Serializable, HideReferenceObjectPicker]
    internal sealed class AuthRuleEntry
    {
        [SerializeReference, Tooltip("Маска адреса. Вид маски выбирается в поле; проверка строки — в самой маске.")]
        private Mask mask;

        [SerializeReference, Tooltip("Провайдер авторизации, применяемый при совпадении маски.")]
        private AuthProvider provider;

        /// <summary>Собрать правило ядра из маски и провайдера этого элемента.</summary>
        internal AuthRule ToRule() => new(mask, provider);
    }
}
