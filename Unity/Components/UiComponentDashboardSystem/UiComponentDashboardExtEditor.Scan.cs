#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEditor;
using UnityEngine;
using Vortex.Unity.UI.UIComponents;
using Object = UnityEngine.Object;

namespace Vortex.Unity.Components.UiComponentDashboardSystem
{
    /// <summary>
    /// Обход поддерева, Scan и проверка актуальности индекса (ТЗ 2.1, 2.2).
    /// </summary>
    public partial class UiComponentDashboard
    {
        /// <summary>Актуальность нужно пересчитать при следующем обращении.</summary>
        [NonSerialized] private bool _staleDirty = true;

        /// <summary>Последний результат проверки актуальности.</summary>
        [NonSerialized] private bool _isStale;

        /// <summary><see cref="UIComponent"/> последнего обхода — задаёт порядок «по иерархии».</summary>
        [NonSerialized] private readonly List<UIComponent> _traversal = new();

        /// <summary>Вложенные дашборды последнего обхода.</summary>
        [NonSerialized] private readonly List<UiComponentDashboard> _traversalNested = new();

        /// <summary>
        /// Перезаписать индекс и вложенные дашборды результатом обхода — одним шагом Undo, с prefab-оверрайдом.
        /// </summary>
        [Button(ButtonSizes.Large), GUIColor(nameof(GetScanColor)), PropertyOrder(0), ShowIf(nameof(IsSingleSelection)),
         HorizontalGroup(HeaderButtonsGroup, Order = 0)]
        private void Scan()
        {
            var components = new List<UIComponent>();
            var dashboards = new List<UiComponentDashboard>();
            Collect(components, dashboards);

            using var serialized = new SerializedObject(this);
            WriteArray(serialized.FindProperty(nameof(index)), components);
            WriteArray(serialized.FindProperty(nameof(nested)), dashboards);
            serialized.ApplyModifiedProperties();

            MarkChanged();
        }

        /// <summary>
        /// Обход поддерева, включая неактивные объекты: вложенные дашборды первого уровня и <see cref="UIComponent"/>
        /// вне их поддеревьев, сверху вниз по иерархии.
        /// </summary>
        private void Collect(List<UIComponent> components, List<UiComponentDashboard> dashboards)
        {
            components.Clear();
            dashboards.Clear();

            // Обход в глубину: родитель идёт раньше потомков, поэтому вложенный во вложенный отсекается проверкой.
            foreach (var dashboard in GetComponentsInChildren<UiComponentDashboard>(true))
                if (dashboard != this && !IsUnderAny(dashboard.transform, dashboards))
                    dashboards.Add(dashboard);

            foreach (var component in GetComponentsInChildren<UIComponent>(true))
                if (!IsUnderAny(component.transform, dashboards))
                    components.Add(component);
        }

        private static bool IsUnderAny(Transform target, List<UiComponentDashboard> roots)
        {
            foreach (var root in roots)
                if (target.IsChildOf(root.transform))
                    return true;
            return false;
        }

        private static void WriteArray<T>(SerializedProperty array, List<T> values) where T : Object
        {
            array.arraySize = values.Count;
            for (var i = 0; i < values.Count; i++)
                array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        /// <summary>
        /// Индекс устарел: есть удалённый элемент, набор отличается от обхода или набор вложенных дашбордов
        /// отличается. Результат хранится до следующего события редактора.
        /// </summary>
        private bool IsStale()
        {
            RefreshTraversal();
            return _isStale;
        }

        /// <summary>
        /// Если после события редактора обход устарел — обойти поддерево заново и пересчитать актуальность.
        /// Обход задаёт и порядок групп «по иерархии».
        /// </summary>
        private void RefreshTraversal()
        {
            if (!_staleDirty)
                return;

            _staleDirty = false;
            Collect(_traversal, _traversalNested);
            _isStale = HasNull(index) || HasNull(nested)
                                      || !SameSet(index, _traversal) || !SameSet(nested, _traversalNested);
        }

        private Color GetScanColor() => IsStale() ? new Color(1, 0.3f, 0.3f, 1) : new Color(0.9f, 0.9f, 0.9f, 1);

        private static bool HasNull<T>(T[] values) where T : Object
        {
            foreach (var value in values)
                if (value == null)
                    return true;
            return false;
        }

        private static bool SameSet<T>(T[] stored, List<T> actual) =>
            stored.Length == actual.Count && new HashSet<T>(stored).SetEquals(actual);
    }
}
#endif
