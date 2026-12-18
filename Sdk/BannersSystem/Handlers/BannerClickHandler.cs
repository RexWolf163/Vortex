using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;
using Vortex.Sdk.BannersSystem.Bus;
#if UNITY_EDITOR
using Vortex.Sdk.BannersSystem.Editor;
using Vortex.Unity.DataTestsSystem.SelfCheck;
#endif

namespace Vortex.Sdk.BannersSystem.Handlers
{
    /// <summary>
    /// Реакция вёрстки на клик по баннеру с заданным ключом: вызывает <see cref="UnityEvent"/>.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Подписан, только пока включён. Рассылка события идёт по снимку подписчиков, поэтому хэндлер, выключенный
    /// реакцией другого подписчика в той же рассылке, отсекается проверкой включённости (ТЗ 1.6).</item>
    /// <item>Ключ — из пресета: баннер, который есть только на сервере, не обрабатывается, пока его ключ не
    /// появится в пресете.</item>
    /// </list>
    /// </remarks>
    public sealed class BannerClickHandler : MonoBehaviour
#if UNITY_EDITOR
        , ISelfCheck
#endif
    {
        [SerializeField, ValueDropdown("PresetKeys"), Tooltip("Ключ баннера из пресета.")]
        private string key;

        [SerializeField, Tooltip("Реакция на клик по баннеру с этим ключом.")]
        private UnityEvent onClick = new();

        private void OnEnable() => BannersBus.OnClick += Handle;

        private void OnDisable() => BannersBus.OnClick -= Handle;

        private void Handle(string clicked)
        {
            if (!isActiveAndEnabled || !string.Equals(clicked, key, StringComparison.Ordinal))
                return;
            onClick.Invoke();
        }

#if UNITY_EDITOR
        private IEnumerable<string> PresetKeys() => BannerSetPresetFinder.Keys();

        /// <summary>Самопроверка: ключ есть в пресете (ТЗ 1.6); пресета нет — проверить не по чему.</summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck() => BannerSetPresetFinder.CheckKey(key, nameof(key));
#endif
    }
}
