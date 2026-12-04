#if UNITY_EDITOR
using System;
using UnityEditor;
using Vortex.Unity.Components.Misc.Controls;
using Vortex.Unity.UI.UIComponents;
using Vortex.Unity.UI.UIComponents.Parts;

namespace Vortex.Unity.Components.UiComponentDashboardSystem.Editor
{
    /// <summary>
    /// Органы управления <see cref="SetActionComponent"/>: <c>UnityEvent</c> (встроенная отрисовка Unity),
    /// позиция части <see cref="UIComponentButton"/> и кнопка указателя клика (ЛКМ / ПКМ).
    /// </summary>
    internal sealed class SetActionComponentView : ControlView
    {
        /// <inheritdoc />
        public override Type ControlType => typeof(SetActionComponent);

        /// <inheritdoc />
        public override void Draw(SerializedObject control)
        {
            EditorGUILayout.PropertyField(control.FindProperty(SetActionComponent.EventsField));

            var target = (UIComponent)control.FindProperty(SetActionComponent.UiComponentField).objectReferenceValue;
            ControlPositionField.Draw(control.FindProperty(SetActionComponent.PositionField), target,
                typeof(UIComponentButton));
            EditorGUILayout.PropertyField(control.FindProperty(SetActionComponent.ButtonField));
        }
    }
}
#endif
