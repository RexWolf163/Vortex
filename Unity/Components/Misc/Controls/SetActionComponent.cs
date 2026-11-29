using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;
using Vortex.Unity.EditorTools.Attributes;
using Vortex.Unity.UI.UIComponents;
using Vortex.Unity.UI.UIComponents.Attributes;
using Vortex.Unity.UI.UIComponents.Parts;

namespace Vortex.Unity.Components.Misc.Controls
{
    /// <summary>
    /// Компонент для линковки методов внешних классов
    /// </summary>
    [RequireComponent(typeof(UIComponent))]
    public class SetActionComponent : MonoBehaviour, IUIComponentControl
    {
        /// <summary>
        /// Линки на onClick
        /// </summary>
        [SerializeField] private UnityEvent events;

        [SerializeField, AutoLink] private UIComponent uiComponent;

        [SerializeField, UIComponentLink(typeof(UIComponentButton), "uiComponent"), TitleGroup("Link")]
        private int position = -1;

        // Имена сериализованных полей для редакторских видов (UiComponentDashboard): nameof держит связь
        // при переименовании поля.
        internal const string EventsField = nameof(events);
        internal const string UiComponentField = nameof(uiComponent);
        internal const string PositionField = nameof(position);

        /// <inheritdoc />
        UIComponent IUIComponentControl.Target => uiComponent;

        /// <summary>
        /// Пусто: эффект скрипта — привязка обработчика при запуске (<c>OnEnable</c>); в edit-mode обработчик
        /// не сохраняется, выставлять нечего.
        /// </summary>
        void IUIComponentControl.Apply()
        {
        }

        private void OnEnable()
        {
            if (uiComponent == null)
            {
                Debug.LogError($"Target for SetText:{name} component is missing.", this);
                return;
            }

            if (position < 0)
                uiComponent.SetAction(events.Invoke);
            else
                uiComponent.SetAction(events.Invoke, position);
        }

        private void OnDisable()
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
                if (uiComponent == null)
                    return;
#endif
            if (position < 0)
                uiComponent.SetAction(null);
            else
                uiComponent.SetAction(null, position);
        }
    }
}