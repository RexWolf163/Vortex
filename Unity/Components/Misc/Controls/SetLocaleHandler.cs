using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Core.Extensions.DefaultEnums;
using Vortex.Core.LocalizationSystem;
using Vortex.Core.LocalizationSystem.Bus;
using Vortex.Unity.LocalizationSystem;
using Vortex.Unity.UI.UIComponents;

namespace Vortex.Unity.Components.Misc.Controls
{
    public class SetLocaleHandler : MonoBehaviour, IUIComponentControl
    {
        [SerializeField] private UIComponent uiComponent;

        // Имена сериализованных полей для редакторских видов (UiComponentDashboard): nameof держит связь
        // при переименовании поля.
        internal const string UiComponentField = nameof(uiComponent);
        internal const string LanguageField = nameof(language);
        internal const string UseSwitchField = nameof(useSwitch);

        /// <inheritdoc />
        UIComponent IUIComponentControl.Target => uiComponent;

        /// <inheritdoc />
        void IUIComponentControl.Apply() => Refresh();

        [SerializeField, Language] private string language;

        [SerializeField] private bool useSwitch;

        private void Awake() => uiComponent.SetAction(Run);

        public void Run()
        {
            if (!isActiveAndEnabled)
                return;
            Localization.SetCurrentLanguage(language);
        }

        [Button("Set Locale")]
        private void Refresh()
        {
            // Invariant: это КЛЮЧ перевода. Культурная ToUpper() на турецкой локали даёт "İD"/"İT"/"Fİ"/"Vİ"
            // для кодов id/it/fi/vi — ключ не находится, язык подписан неверно.
            uiComponent.SetText(language.ToUpperInvariant().Translate());
            if (!useSwitch)
                return;
            uiComponent.SetSwitcher(
                Localization.GetCurrentLanguage() == language ? SwitcherState.On : SwitcherState.Off);
        }

        /// <summary>
        /// Подписка на смену языка — только пока объект включён (выключенный не обновляется). При включении подпись
        /// выставляется сразу, если локализация готова; иначе — по её инициализации.
        /// </summary>
        private void OnEnable()
        {
            Localization.OnLocalizationChanged += Refresh;
            if (Localization.IsInit)
                Refresh();
            else
                Localization.OnInit += Refresh;
        }

        private void OnDisable()
        {
            Localization.OnLocalizationChanged -= Refresh;
            Localization.OnInit -= Refresh;
        }
    }
}