#if UNITY_EDITOR
using System.Collections;
using Sirenix.OdinInspector.Editor;
using Spine.Unity;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Vortex.SpineExtensions.Links
{
    /// <summary>
    /// Редакторское распознавание скелета Spine: признак «объект — скелет Spine» и разрешение объекта-владельца
    /// свойства инспектора с пропуском списков (для элемента массива владелец — объект, в котором лежит массив)
    /// </summary>
    internal static class SpineSkeletonLookup
    {
        /// <summary>
        /// Объект — скелет Spine: живой компонент с данными скелета, чьё состояние анимации ведёт он сам либо,
        /// в Spine 4.3, соседний компонент на том же объекте. Та же формула, что у <see cref="SpineCompat.GetAnimationState"/>
        /// </summary>
        internal static bool IsSpineSkeleton(Object obj) =>
            obj != null && obj is Component component && obj is IHasSkeletonDataAsset &&
            (component is IAnimationStateComponent || component.GetComponent<IAnimationStateComponent>() != null);

        /// <summary>
        /// Значение-владелец свойства: ближайший родитель, не являющийся списком; у корня — первый объект дерева
        /// </summary>
        internal static object ResolveOwner(InspectorProperty property)
        {
            var parent = property.ParentValueProperty;
            while (parent != null && parent.ValueEntry?.WeakSmartValue is IList)
                parent = parent.ParentValueProperty;
            if (parent != null)
                return parent.ValueEntry?.WeakSmartValue;
            var targets = property.Tree.WeakTargets;
            return targets.Count > 0 ? targets[0] : null;
        }
    }
}
#endif
