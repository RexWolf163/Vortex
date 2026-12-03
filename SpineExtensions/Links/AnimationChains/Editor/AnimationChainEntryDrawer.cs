#if UNITY_EDITOR
using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEngine;
using Vortex.SpineExtensions.Links.AnimationChains.Model;

namespace Vortex.SpineExtensions.Links.AnimationChains.Editor
{
    /// <summary>
    /// Строка <see cref="AnimationChainEntry"/> в инспекторе: <c>[условие] => [вход]</c>, имена выбираются из анимаций
    /// скелета цепочки-владельца (у входа — пункт <c>[NONE]</c>); без скелета Spine или вне цепочки — текстом.
    /// Замечания по строке показывает плашка цепочки
    /// </summary>
    public sealed class AnimationChainEntryDrawer : OdinValueDrawer<AnimationChainEntry>
    {
        protected override void DrawPropertyLayout(GUIContent label)
        {
            var chain = SpineSkeletonLookup.ResolveOwner(Property) as AnimationChain;
            var names = chain != null && SpineAnimationPopup.TryGetAnimationNames(chain.Skeleton, out var found)
                ? found
                : null;

            EditorGUILayout.BeginHorizontal();
            if (label != null)
                EditorGUILayout.PrefixLabel(label);
            SpineAnimationPopup.DrawLayout(Property.Children["condition"], names, null, GUILayout.MinWidth(60f));
            GUILayout.Label("=>", GUILayout.Width(22f));
            SpineAnimationPopup.DrawLayout(Property.Children["incoming"], names, SpineAnimationPopup.NonePlaceholder,
                GUILayout.MinWidth(60f));
            EditorGUILayout.EndHorizontal();
        }
    }
}
#endif
