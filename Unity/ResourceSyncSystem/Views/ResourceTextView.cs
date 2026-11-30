using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Core.AppSystem.Bus;
using Vortex.Core.Extensions.LogicExtensions.SerializationSystem;
using Vortex.Core.LocalizationSystem;
using Vortex.Core.LocalizationSystem.Bus;
using Vortex.Core.ResourceSyncSystem.Bus;
using Vortex.Core.ResourceSyncSystem.Model;
using Vortex.Core.System.Enums;
using Vortex.Unity.EditorTools.Attributes;
using Vortex.Unity.LocalizationSystem;
using Vortex.Unity.ResourceSyncSystem.Attributes;
using Vortex.Unity.ResourceSyncSystem.Model.Content;
using Vortex.Unity.UI.UIComponents;
using Vortex.Unity.UI.UIComponents.Attributes;
using Vortex.Unity.UI.UIComponents.Parts;

namespace Vortex.Unity.ResourceSyncSystem.Views
{
    /// <summary>
    /// Показ локализованного текста записи кэша по ключу в <see cref="UIComponent"/>. Запись — словарь
    /// «язык → перевод» (вид <see cref="DictionaryContent"/>): перевод текущего языка ставится как есть. Записи нет,
    /// она не разобралась или в ней нет текущего языка — ключ локализации по умолчанию, как у
    /// <c>SetTextComponent</c>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Переводит вьюшка, а не <see cref="UIComponent"/>: у него снять «useLocalization», иначе перевод из записи
    /// уйдёт на перевод как ключ. Другие переводимые текстовые позиции того же компонента — разнести по отдельным
    /// компонентам в вёрстке.
    /// </para>
    /// <para>
    /// Показ обновляется при готовности кэша, удаче своего ключа, смене языка, готовности локализации и старте
    /// приложения. Неудача запуска ничего не меняет. При выключенном пакете — ключ по умолчанию.
    /// </para>
    /// <para>
    /// Записи нет — ключ по умолчанию без ошибки. Запись не разобралась или в ней нет текущего языка — ключ
    /// по умолчанию и ошибка в лог. Исключение — ошибка в лог и прерывание обновления: текст прежний, подписки
    /// целы.
    /// </para>
    /// </remarks>
    [RequireComponent(typeof(UIComponent))]
    public sealed class ResourceTextView : MonoBehaviour
    {
        private const string TranslatorWarning =
            "Переводит эта вьюшка, а не UIComponent: у UIComponent снять «useLocalization», иначе перевод из записи " +
            "уйдёт на перевод как ключ. Другие переводимые текстовые позиции этого UIComponent — разнести по " +
            "отдельным компонентам в вёрстке.";

        [SerializeField, ResourceKey(typeof(DictionaryContent)),
         Tooltip("Ключ провайдера вида «словарь»: язык → перевод.")]
        private string key;

        [SerializeField, AutoLink, InfoBox(TranslatorWarning, InfoMessageType.Warning)]
        private UIComponent uiComponent;

        [SerializeField, UIComponentLink(typeof(UIComponentText), "uiComponent")]
        private int position = -1;

        [SerializeField, LocalizationKey,
         Tooltip("Ключ локализации: показывается, пока записи нет, она не разобралась или в ней нет текущего языка.")]
        private string defaultKey;

        [SerializeField, Tooltip("Переводить ключ по умолчанию. Перевод из записи ставится как есть.")]
        private bool useLocalization = true;

        // Последнее принятое значение записи; null — записи нет
        private string _value;

        // Переводы из _value по языку (без учёта регистра); null — записи нет или она не разобралась
        private Dictionary<string, string> _translations;

        private void OnEnable()
        {
            ResourceSync.OnReady += OnCacheReady;
            Localization.OnLocalizationChanged += Refresh;
            Localization.OnInit += Refresh;
            App.OnStart += Refresh;
        }

        private void OnDisable()
        {
            ResourceSync.OnReady -= OnCacheReady;
            ResourceSync.OnResult -= HandleResult;
            Localization.OnLocalizationChanged -= Refresh;
            Localization.OnInit -= Refresh;
            App.OnStart -= Refresh;
        }

        // Подписка — до первого показа: сбой показа не должен оставить вьюшку без обновлений
        private void OnCacheReady()
        {
            ResourceSync.OnResult += HandleResult;
            Accept(ResourceSync.TryGet(key, out var value) ? value : null);
        }

        private void HandleResult(ResourceResult result)
        {
            if (result.Value != null && string.Equals(result.Key, key, StringComparison.Ordinal))
                Accept(result.Value);
        }

        // Принять значение записи: новое — разобрать, затем показать. Исключение — прерывание, состояние прежнее
        private void Accept(string value)
        {
            try
            {
                if (!string.Equals(value, _value, StringComparison.Ordinal))
                {
                    _translations = value == null ? null : Parse(value);
                    _value = value;
                }
            }
            catch (Exception exception)
            {
                Debug.LogError($"[ResourceSync] «{key}»: приём записи прерван исключением — {exception}", this);
                return;
            }

            Refresh();
        }

        // Словарь «язык → перевод» без пустых значений; null — запись не разобралась (ошибка в лог один раз)
        private Dictionary<string, string> Parse(string value)
        {
            var parsed = value.DeserializeProperties<Dictionary<string, string>>();
            var translations = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (parsed != null)
                foreach (var pair in parsed)
                    if (pair.Key != null && pair.Value != null)
                        translations[pair.Key] = pair.Value;

            if (translations.Count > 0)
                return translations;

            Debug.LogError($"[ResourceSync] «{key}»: запись ({value.Length} символов) не разобрана в словарь " +
                           "«язык → перевод» — ключ по умолчанию.", this);
            return null;
        }

        // Одно обновление показа. Исключение — ошибка в лог и прерывание: текст прежний, подписки целы
        private void Refresh()
        {
            try
            {
                if (!IsLocalizationReady())
                    return;
                Apply(Resolve());
            }
            catch (Exception exception)
            {
                Debug.LogError($"[ResourceSync] «{key}»: обновление текста прервано исключением — {exception}", this);
            }
        }

        // Перевод текущего языка из записи; иначе — ключ по умолчанию
        private string Resolve()
        {
            if (_translations != null)
            {
                var language = Localization.GetCurrentLanguage();
                if (language != null && _translations.TryGetValue(language, out var text))
                    return text;

                Debug.LogError($"[ResourceSync] «{key}»: в записи нет перевода для языка «{language}» — " +
                               "ключ по умолчанию.", this);
            }

            return useLocalization ? defaultKey.Translate() : defaultKey;
        }

        // Как у SetTextComponent: до старта приложения индекс локализации может быть не готов
        private static bool IsLocalizationReady()
        {
            var state = App.GetState();
            return state >= AppStates.Running || state == AppStates.Unfocused;
        }

        private void Apply(string text)
        {
            if (position < 0)
                uiComponent.SetText(text);
            else
                uiComponent.SetText(text, position);
        }
    }
}
