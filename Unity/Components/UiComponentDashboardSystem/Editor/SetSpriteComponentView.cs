#if UNITY_EDITOR
using System;
using UnityEditor;
using Vortex.Unity.Components.Misc.Controls;
using Vortex.Unity.UI.UIComponents;
using Vortex.Unity.UI.UIComponents.Parts;

namespace Vortex.Unity.Components.UiComponentDashboardSystem.Editor
{
    /// <summary>
    /// Органы управления <see cref="SetSpriteComponent"/>: спрайт и позиция части <see cref="UIComponentGraphic"/>.
    /// </summary>
    internal sealed class SetSpriteComponentView : ControlView
    {
        /// <inheritdoc />
        public override Type ControlType => typeof(SetSpriteComponent);

        /// <inheritdoc />
        public override void Draw(SerializedObject control)
        {
            EditorGUILayout.PropertyField(control.FindProperty(SetSpriteComponent.SpriteField));

            var target = (UIComponent)control.FindProperty(SetSpriteComponent.UiComponentField).objectReferenceValue;
            ControlPositionField.Draw(control.FindProperty(SetSpriteComponent.PositionField), target,
                typeof(UIComponentGraphic));
        }
    }
}
#endif
