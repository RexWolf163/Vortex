#if UNITY_EDITOR
using System;
using System.Linq;
using Sirenix.OdinInspector.Editor;
using Spine.Unity;
using UnityEditor;
using UnityEngine;
using Vortex.Unity.EditorTools.Elements;
using Object = UnityEngine.Object;

namespace Vortex.SpineExtensions.Links
{
    /// <summary>
    /// Редакторский выбор имени анимации скелета для строкового свойства Odin: выпадашка с поиском по анимациям
    /// скелета и заглушкой (выбор заглушки — пустая строка) либо, без данных скелета, текстовое поле.
    /// Выбор из выпадашки записывается после перерисовки (ответ приходит из окна попапа), текст — сразу
    /// </summary>
    internal static class SpineAnimationPopup
    {
        /// <summary>Заглушка «анимация не задана»</summary>
        internal const string NonePlaceholder = "[NONE]";

        /// <summary>
        /// Имена анимаций скелета; <c>false</c> — объект не скелет Spine или данные скелета не назначены
        /// </summary>
        internal static bool TryGetAnimationNames(Object skeleton, out string[] names)
        {
            if (SpineSkeletonLookup.IsSpineSkeleton(skeleton) && skeleton is IHasSkeletonDataAsset hasData &&
                hasData.SkeletonDataAsset != null)
            {
                names = hasData.SkeletonDataAsset.GetSkeletonData(true).Animations.Select(a => a.Name).ToArray();
                return true;
            }

            names = null;
            return false;
        }

        /// <summary>
        /// Поле имени: выпадашка по <paramref name="names"/> или текстовое поле при <c>names == null</c>.
        /// <paramref name="placeholder"/> <c>null</c> — штатная заглушка <see cref="SearchablePopup"/>
        /// </summary>
        internal static void DrawLayout(InspectorProperty nameProperty, string[] names, string placeholder,
            params GUILayoutOption[] options)
        {
            var current = (string)nameProperty.ValueEntry.WeakSmartValue;
            if (names == null)
            {
                var text = EditorGUILayout.TextField(current ?? string.Empty, options);
                if (text != current)
                    nameProperty.ValueEntry.WeakSmartValue = text;
                return;
            }

            var rect = GUILayoutUtility.GetRect(GUIContent.none, EditorStyles.popup, options);
            SearchablePopup.Draw(rect, names, Array.IndexOf(names, current), placeholder, index =>
            {
                var picked = index >= 0 && index < names.Length ? names[index] : string.Empty;
                nameProperty.Tree.DelayActionUntilRepaint(() => nameProperty.ValueEntry.WeakSmartValue = picked);
            });
        }
    }
}
#endif
