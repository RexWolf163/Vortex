#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;
using Vortex.Core.LocalizationSystem;
using Vortex.Unity.Components.Misc.Controls;
using Vortex.Unity.EditorTools.Elements;
using Vortex.Unity.Extensions.Editor;
using Vortex.Unity.UI.UIComponents;
using Vortex.Unity.UI.UIComponents.Parts;

namespace Vortex.Unity.Components.UiComponentDashboardSystem.Editor
{
    /// <summary>
    /// Органы управления <see cref="SetTextComponent"/>: выбор ключа из списка локализации, превью перевода ключа,
    /// <c>useLocalization</c>, позиция части <see cref="UIComponentText"/>.
    /// </summary>
    internal sealed class SetTextComponentView : ControlView
    {
        /// <summary>Длина превью перевода, после которой текст обрезается.</summary>
        private const int PreviewMaxLength = 320;

        /// <summary>Высота поля превью перевода.</summary>
        private const int PreviewHeight = 50;

        /// <inheritdoc />
        public override Type ControlType => typeof(SetTextComponent);

        /// <inheritdoc />
        public override void Draw(SerializedObject control)
        {
            var key = control.FindProperty(SetTextComponent.KeyField);

            var previewRect = EditorGUILayout.GetControlRect(false, PreviewHeight);
            var keyLine = EditorGUILayout.GetControlRect();
            var keyLabel = EditorGUI.BeginProperty(keyLine, new GUIContent(key.displayName), key);
            var keyRect = EditorGUI.PrefixLabel(keyLine, keyLabel);
            DrawingUtility.DrawSelector(keyRect, key, LocalizationListsCache.Keys,
                currentIndex: LocalizationListsCache.IndexOfKey(key.stringValue));
            EditorGUI.EndProperty();

            var isEmpty = string.IsNullOrWhiteSpace(key.stringValue);
            var message = isEmpty ? "<b>Empty. Choose a key!</b>" : key.stringValue.Translate();
            if (message.Length > PreviewMaxLength)
                message = message.Substring(0, PreviewMaxLength) + "...";
            RichTextHelpBox.Create(previewRect, message, isEmpty ? MessageType.Error : MessageType.Info);

            EditorGUILayout.PropertyField(control.FindProperty(SetTextComponent.UseLocalizationField));

            var target = (UIComponent)control.FindProperty(SetTextComponent.UiComponentField).objectReferenceValue;
            ControlPositionField.Draw(control.FindProperty(SetTextComponent.PositionField), target,
                typeof(UIComponentText));
        }
    }
}
#endif
