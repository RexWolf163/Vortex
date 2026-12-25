using UnityEngine;

namespace Vortex.BattleSystem.Examples.BattleUi.View.Handlers.Pawns
{
    /// <summary>
    /// Глубина пешки для порядка отрисовки в общем слое пешек (<see cref="PawnLayerSorter"/>): чем ниже на экране точка
    /// пешки, тем ближе к зрителю, больше глубина и тем позже пешка рисуется. Сам порядок не меняет — его выставляет
    /// сортировщик слоя по индексу в иерархии.
    /// <list type="bullet">
    /// <item>Высота — доля высоты области (<see cref="PawnHeight"/>, та же, что у <see cref="PawnScaleHandler"/>) точки
    /// <see cref="point"/>; на <c>Container</c> — глубина следует за перемещением пешки.</item>
    /// <item><see cref="Depth"/> = глубина (0 вверху … <see cref="depthRange"/> внизу) + подъём (<see cref="SetBoost"/>,
    /// например на время атаки).</item>
    /// </list>
    /// </summary>
    public class PawnDepthSorter : MonoBehaviour
    {
        /// <summary>
        /// Чья высота — точка пешки; не задана — этот объект
        /// </summary>
        [SerializeField] private Transform point;

        /// <summary>
        /// Область выравнивания — как у масштаба пешек
        /// </summary>
        [SerializeField] private PawnScaleHandler.Area area = PawnScaleHandler.Area.RootCanvas;

        /// <summary>
        /// Прибавка к глубине от верха до низа области: внизу — это значение
        /// </summary>
        [SerializeField, Min(0)] private int depthRange = 99;

        /// <summary>
        /// Прибавка к глубине поверх высоты (например, атакующий над всеми)
        /// </summary>
        private int _boost;

        /// <summary>
        /// Последняя посчитанная глубина — остаётся, если области нет
        /// </summary>
        private float _depth;

        /// <summary>
        /// Предупреждение об отсутствии <see cref="PawnScaleTarget"/> уже выведено
        /// </summary>
        private bool _missingTargetLogged;

        /// <summary>
        /// Корневой канвас для режима RootCanvas — ищется один раз и сбрасывается при смене родителя
        /// (<see cref="OnTransformParentChanged"/>); вне игры ищется при каждом расчёте
        /// </summary>
        private Canvas _rootCanvas;

        private bool _rootCanvasFound;

        private Canvas RootCanvas(Transform from)
        {
            if (!_rootCanvasFound || !Application.isPlaying)
            {
                _rootCanvas = PawnHeight.FindRootCanvas(from);
                _rootCanvasFound = true;
            }

            return _rootCanvas;
        }

        private void OnTransformParentChanged() => _rootCanvasFound = false;

        /// <summary>
        /// Прибавка к глубине поверх высоты; 0 — без подъёма
        /// </summary>
        public void SetBoost(int boost) => _boost = boost;

        /// <summary>
        /// Глубина по текущему положению: больше — ближе к зрителю. Области нет — прошлая высота (предупреждение в лог
        /// один раз) с текущим подъёмом
        /// </summary>
        public float Depth
        {
            get
            {
                var from = point != null ? point : transform;
                var root = area == PawnScaleHandler.Area.RootCanvas ? RootCanvas(from) : null;
                if (PawnHeight.TryGetShare(from, area, root, out var share))
                {
                    _missingTargetLogged = false;
                    _depth = (1f - share) * depthRange;
                }
                else if (!_missingTargetLogged)
                {
                    Debug.LogWarning($"[PawnDepthSorter] Нет {nameof(PawnScaleTarget)} на сцене — глубина не меняется",
                        this);
                    _missingTargetLogged = true;
                }

                return _depth + _boost;
            }
        }
    }
}
