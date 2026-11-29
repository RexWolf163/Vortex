#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;
using Vortex.Unity.Components.Misc.Controls;
using Vortex.Unity.EditorTools.Elements;

namespace Vortex.Unity.Components.UiComponentDashboardSystem.Editor
{
    /// <summary>
    /// Органы управления <see cref="SetLocaleHandler"/>: выбор языка из списка языков и <c>useSwitch</c>.
    /// </summary>
    internal sealed class SetLocaleHandlerView : ControlView
    {
        /// <inheritdoc />
        public override Type ControlType => typeof(SetLocaleHandler);

        /// <inheritdoc />
        public override void Draw(SerializedObject control)
        {
            var language = control.FindProperty(SetLocaleHandler.LanguageField);
            var line = EditorGUILayout.GetControlRect();
            var label = EditorGUI.BeginProperty(line, new GUIContent(language.displayName), language);
            var rect = EditorGUI.PrefixLabel(line, label);
            DrawingUtility.DrawSelector(rect, language, LocalizationListsCache.Languages,
                currentIndex: LocalizationListsCache.IndexOfLanguage(language.stringValue));
            EditorGUI.EndProperty();

            EditorGUILayout.PropertyField(control.FindProperty(SetLocaleHandler.UseSwitchField));
        }
    }
}
#endif
