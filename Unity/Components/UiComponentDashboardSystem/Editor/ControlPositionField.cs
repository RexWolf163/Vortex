#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;
using Vortex.Unity.Extensions.Editor;
using Vortex.Unity.UI.UIComponents;
using Vortex.Unity.UI.UIComponents.Parts;

namespace Vortex.Unity.Components.UiComponentDashboardSystem.Editor
{
    /// <summary>
    /// Отрисовка позиции части по образцу <c>UIComponentLinkAttributeDrawer</c>: слайдер от -1 до последней части
    /// заданного типа у целевого <see cref="UIComponent"/>, сообщение при -1 или при позиции вне частей,
    /// иначе неактивное поле с выбранной частью.
    /// </summary>
    internal static class ControlPositionField
    {
        /// <summary>Нарисовать позицию части.</summary>
        /// <param name="position">Сериализованное поле позиции управляющего скрипта (<c>int</c>).</param>
        /// <param name="target">Целевой <see cref="UIComponent"/> скрипта, части которого выбираются.</param>
        /// <param name="partType">Тип части, в которую пишет скрипт.</param>
        public static void Draw(SerializedProperty position, UIComponent target, Type partType)
        {
            EditorGUILayout.GetControlRect(false, EditorGUIUtility.singleLineHeight / 2);
            var rect = EditorGUILayout.GetControlRect(false, EditorGUIUtility.singleLineHeight);

            var parts = target.GetLinks(partType);
            var maxValue = parts.Length == 0 ? 0 : parts.Length - 1;

            var sliderRect = EditorGUILayout.GetControlRect();
            var label = EditorGUI.BeginProperty(sliderRect, new GUIContent(position.displayName), position);
            EditorGUI.BeginChangeCheck();
            var newValue = EditorGUI.IntSlider(sliderRect, label, position.intValue, -1, maxValue);
            if (EditorGUI.EndChangeCheck())
                position.intValue = newValue;
            EditorGUI.EndProperty();

            var value = position.intValue;
            if (value >= 0 && value < parts.Length)
            {
                EditorGUI.BeginDisabledGroup(true);
                EditorGUI.ObjectField(rect, "Target", parts[value], typeof(UIComponentPart), true);
                EditorGUI.EndDisabledGroup();
                return;
            }

            if (value == -1)
                RichTextHelpBox.Create(rect, "Настройка будет применена ко всем компонентам", MessageType.Warning);
            else
                RichTextHelpBox.Create(rect, "<b>Нет компонента-цели для данных</b>", MessageType.Error);
        }
    }
}
#endif
