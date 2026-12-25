using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Vortex.BattleSystem.Examples.BattleUi.View.Handlers.Pawns
{
    /// <summary>
    /// Общий слой пешек: порядок отрисовки детей — по их глубине (<see cref="PawnDepthSorter.Depth"/>), через индекс в
    /// иерархии, без вложенных канвасов. Чем больше глубина, тем позже ребёнок в иерархии и тем выше рисуется.
    /// <list type="bullet">
    /// <item>Сортируются все дети: без <see cref="PawnDepthSorter"/> или выключенные — в начале (под пешками), в своём
    /// прежнем порядке; равная глубина — тоже прежний порядок (без мерцания).</item>
    /// <item>Пересчёт — каждый кадр в LateUpdate после ведомых точек (<see cref="PointSlave"/>): позиции этого кадра
    /// уже выставлены. Индексы меняются, только если порядок изменился.</item>
    /// <item>Кнопка «Test» — отсортировать сразу, в том числе в редакторе вне игры.</item>
    /// </list>
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public class PawnLayerSorter : MonoBehaviour
    {
        /// <summary>
        /// Сортировщики глубины детей; пересобираются при смене состава детей
        /// </summary>
        private readonly Dictionary<Transform, PawnDepthSorter> _sorters = new();

        private readonly List<Entry> _order = new();

        private struct Entry
        {
            public Transform Child;
            public float Depth;
            public int Index;
        }

        private void OnTransformChildrenChanged() => _sorters.Clear();

        private void LateUpdate() => Sort();

        /// <summary>
        /// Выставить порядок детей по глубине
        /// </summary>
        [Button("Test")]
        public void Sort()
        {
            if (!Application.isPlaying)
                _sorters.Clear();

            _order.Clear();
            for (var i = 0; i < transform.childCount; i++)
            {
                var child = transform.GetChild(i);
                var sorter = SorterOf(child);
                var depth = sorter != null && child.gameObject.activeInHierarchy ? sorter.Depth : float.MinValue;
                _order.Add(new Entry { Child = child, Depth = depth, Index = i });
            }

            _order.Sort((a, b) => a.Depth != b.Depth ? a.Depth.CompareTo(b.Depth) : a.Index.CompareTo(b.Index));

            for (var i = 0; i < _order.Count; i++)
            {
                if (_order[i].Child.GetSiblingIndex() == i)
                    continue;
#if UNITY_EDITOR
                if (!Application.isPlaying)
                {
                    Undo.SetSiblingIndex(_order[i].Child, i, "Pawn Layer Sort");
                    continue;
                }
#endif
                _order[i].Child.SetSiblingIndex(i);
            }
        }

        private PawnDepthSorter SorterOf(Transform child)
        {
            if (!_sorters.TryGetValue(child, out var sorter))
            {
                sorter = child.GetComponent<PawnDepthSorter>();
                _sorters[child] = sorter;
            }

            return sorter;
        }
    }
}
