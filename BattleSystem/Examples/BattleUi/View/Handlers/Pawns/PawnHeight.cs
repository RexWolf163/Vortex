using UnityEngine;

namespace Vortex.BattleSystem.Examples.BattleUi.View.Handlers.Pawns
{
    /// <summary>
    /// Высота точки пешки в области выравнивания — общий расчёт для масштаба (<see cref="PawnScaleHandler"/>) и
    /// порядка отрисовки (<see cref="PawnDepthSorter"/>), чтобы «глубина» пешки считалась одинаково. Сам ничего не ищет:
    /// корневой канвас передаёт хэндлер, найдя его один раз (<see cref="FindRootCanvas"/>) и закешировав
    /// </summary>
    internal static class PawnHeight
    {
        /// <summary>
        /// Корневой канвас над объектом; канваса нет — <c>null</c>. Поиск по иерархии — вызывать при смене родителя, не
        /// каждый кадр
        /// </summary>
        public static Canvas FindRootCanvas(Transform from)
        {
            var canvas = from.GetComponentInParent<Canvas>();
            return canvas != null ? canvas.rootCanvas : null;
        }

        /// <summary>
        /// Доля высоты области, на которой стоит точка: 0 — низ, 1 — верх; ниже и выше — крайние значения.
        /// Область — <see cref="PawnScaleTarget"/> (режим <see cref="PawnScaleHandler.Area.ScaleTarget"/>; его нет на
        /// сцене — <c>false</c>) или <paramref name="rootCanvas"/> (нет его — экран основной камеры)
        /// </summary>
        public static bool TryGetShare(Transform point, PawnScaleHandler.Area area, Canvas rootCanvas, out float share)
        {
            share = 0f;
            if (area == PawnScaleHandler.Area.ScaleTarget)
            {
                var rect = PawnScaleTarget.Rect;
                if (rect == null)
                    return false;
                share = ShareIn(rect, point.position);
                return true;
            }

            if (rootCanvas != null)
            {
                share = ShareIn((RectTransform)rootCanvas.transform, point.position);
                return true;
            }

            var camera = Camera.main;
            if (camera != null)
                share = Mathf.Clamp01(camera.WorldToViewportPoint(point.position).y);
            return true;
        }

        /// <summary>
        /// Доля высоты прямоугольника, на которой стоит мировая точка (в его локальных координатах)
        /// </summary>
        private static float ShareIn(RectTransform bounds, Vector3 world)
        {
            var rect = bounds.rect;
            var local = bounds.InverseTransformPoint(world);
            return rect.height > 0 ? Mathf.Clamp01((local.y - rect.yMin) / rect.height) : 0f;
        }
    }
}
