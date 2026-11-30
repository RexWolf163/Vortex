using System;
using UnityEngine;
using Vortex.Core.ResourceSyncSystem.Bus;
using Vortex.Core.ResourceSyncSystem.Model;
using Vortex.Unity.EditorTools.Attributes;
using Vortex.Unity.ResourceSyncSystem.Attributes;
using Vortex.Unity.ResourceSyncSystem.Model.Content;
using Vortex.Unity.UI.UIComponents;
using Vortex.Unity.UI.UIComponents.Attributes;
using Vortex.Unity.UI.UIComponents.Parts;

namespace Vortex.Unity.ResourceSyncSystem.Views
{
    /// <summary>
    /// Показ строки записи кэша по ключу в <see cref="UIComponent"/>: при готовности кэша — запись или текст по
    /// умолчанию, затем каждая удача своего ключа. Неудача ничего не меняет.
    /// </summary>
    /// <remarks>
    /// Контракт потребителя пакета: в готовности кэша прочитать запись, затем подписаться на итоги. Текст ставится
    /// как есть: у <see cref="UIComponent"/> нужно снять «useLocalization», иначе строка с сервера уйдёт на перевод
    /// как ключ. При выключенном пакете — текст по умолчанию.
    /// </remarks>
    [RequireComponent(typeof(UIComponent))]
    public sealed class ResourceTextView : MonoBehaviour
    {
        [SerializeField, ResourceKey(typeof(TextContent)), Tooltip("Ключ провайдера вида «текст».")]
        private string key;

        [SerializeField, AutoLink, Tooltip("Компонент интерфейса; у него снять «useLocalization».")]
        private UIComponent uiComponent;

        [SerializeField, UIComponentLink(typeof(UIComponentText), "uiComponent")]
        private int position = -1;

        [SerializeField, Tooltip("Текст, пока записи нет.")]
        private string defaultText;

        private void OnEnable() => ResourceSync.OnReady += OnCacheReady;

        private void OnDisable()
        {
            ResourceSync.OnReady -= OnCacheReady;
            ResourceSync.OnResult -= HandleResult;
        }

        private void OnCacheReady()
        {
            Show(ResourceSync.TryGet(key, out var value) ? value : defaultText);
            ResourceSync.OnResult += HandleResult;
        }

        private void HandleResult(ResourceResult result)
        {
            if (result.Value != null && string.Equals(result.Key, key, StringComparison.Ordinal))
                Show(result.Value);
        }

        private void Show(string text)
        {
            if (position < 0)
                uiComponent.SetText(text);
            else
                uiComponent.SetText(text, position);
        }
    }
}
