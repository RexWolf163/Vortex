using Vortex.BattleSystem.Examples.BattleUi.Config;
using Sirenix.OdinInspector;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Vortex.BattleSystem.Examples.BattleUi.View.Handlers.Pawns
{
    /// <summary>
    /// Масштаб пешки по высоте её точки в области выравнивания: внизу — <see cref="PawnScaleSettings.BottomScale"/>,
    /// вверху — <see cref="PawnScaleSettings.TopScale"/>, между — линейно. Высота — мировая Y этого объекта (на
    /// <c>Container</c> — масштаб следует за перемещением пешки), переведённая в долю высоты области. Ниже низа и выше
    /// верха — крайний масштаб.
    /// <list type="bullet">
    /// <item>Высоту можно брать с отдельной точки «пола» (<see cref="floorPoint"/>) — для объектов, чей ноль не на полу,
    /// например эффектов с опорной точкой в центре. Точка внутри масштабируемого <see cref="target"/> сдвигается вместе с
    /// масштабом: масштаб подстраивается за несколько кадров.</item>
    /// <item>Масштабы и область — из ассета настроек (<see cref="settings"/>), общего для всех, кто масштабируется
    /// одинаково. Ассет не назначен — масштаб не меняется, ошибка в лог (один раз).</item>
    /// <item>Область (<see cref="PawnScaleSettings.Area"/>): корневой канвас (без канваса — экран основной камеры) или
    /// RectTransform синглтона <see cref="PawnScaleTarget"/>. Режима <see cref="Area.ScaleTarget"/> без цели на сцене —
    /// масштаб не меняется, предупреждение в лог (один раз).</item>
    /// <item>Опрос — каждый кадр (Update), только в игре. Масштаб пишется, только если отличается от текущего.</item>
    /// <item>Масштабируется <see cref="target"/> по X и Y; знаки (отражение пешки) и Z сохраняются.</item>
    /// <item>Кнопка «Test» — применить масштаб сразу, в том числе в редакторе вне игры.</item>
    /// </list>
    /// </summary>
    public class PawnScaleHandler : MonoBehaviour
    {
        /// <summary>
        /// Область выравнивания: по её низу и верху считаются крайние масштабы
        /// </summary>
        public enum Area
        {
            /// <summary>
            /// Корневой канвас; без канваса — экран основной камеры
            /// </summary>
            RootCanvas,

            /// <summary>
            /// RectTransform синглтона <see cref="PawnScaleTarget"/>
            /// </summary>
            ScaleTarget,
        }

        /// <summary>
        /// Настройки масштаба: крайние масштабы и область выравнивания
        /// </summary>
        [SerializeField, Tooltip("Ассет настроек масштаба: масштаб внизу и вверху области и сама область.")]
        private PawnScaleSettings settings;

        /// <summary>
        /// Что масштабируется
        /// </summary>
        [SerializeField] private Transform target;

        /// <summary>
        /// Точка «пола», по высоте которой считается масштаб; пусто — сам объект
        /// </summary>
        [SerializeField,
         Tooltip("Точка «пола», по высоте которой считается масштаб. Пусто — сам объект. Для объектов, чей ноль не на " +
                 "полу (например, эффект с опорной точкой в центре).")]
        private Transform floorPoint;

        /// <summary>
        /// Предупреждение об отсутствии <see cref="PawnScaleTarget"/> уже выведено
        /// </summary>
        private bool _missingTargetLogged;

        /// <summary>
        /// Ошибка «ассет настроек не назначен» уже выведена
        /// </summary>
        private bool _missingSettingsLogged;

        /// <summary>
        /// Корневой канвас для режима RootCanvas — ищется один раз и сбрасывается при смене родителя
        /// (<see cref="OnTransformParentChanged"/>); вне игры ищется при каждом применении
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

        private void Update() => Apply();

        /// <summary>
        /// Применить масштаб по текущему положению
        /// </summary>
        [Button("Test")]
        public void Apply()
        {
            if (target == null || !HasSettings() || !TryGetHeightShare(out var share))
                return;
            var scale = Mathf.LerpUnclamped(settings.BottomScale, settings.TopScale, share);
            var current = target.localScale;
            var next = new Vector3(Signed(current.x, scale), Signed(current.y, scale), current.z);
            // Масштаб не изменился — transform не трогается
            if (next == current)
                return;
#if UNITY_EDITOR
            if (!Application.isPlaying)
                Undo.RecordObject(target, "Pawn Scale Test");
#endif
            target.localScale = next;
        }

        /// <summary>
        /// Доля высоты области, на которой стоит этот объект: 0 — низ, 1 — верх (<see cref="PawnHeight"/>). Области нет —
        /// предупреждение в лог один раз и <c>false</c>
        /// </summary>
        private bool TryGetHeightShare(out float share)
        {
            var area = settings.Area;
            var point = floorPoint != null ? floorPoint : transform;
            if (PawnHeight.TryGetShare(point, area, area == Area.RootCanvas ? RootCanvas(transform) : null, out share))
            {
                _missingTargetLogged = false;
                return true;
            }

            if (!_missingTargetLogged)
                Debug.LogWarning($"[PawnScaleHandler] Нет {nameof(PawnScaleTarget)} на сцене — масштаб не меняется", this);
            _missingTargetLogged = true;
            return false;
        }

        /// <summary>
        /// Ассет настроек назначен; нет — ошибка в лог один раз и <c>false</c>
        /// </summary>
        private bool HasSettings()
        {
            if (settings != null)
            {
                _missingSettingsLogged = false;
                return true;
            }

            if (!_missingSettingsLogged)
                Debug.LogError($"[PawnScaleHandler] Не назначен ассет настроек ({nameof(PawnScaleSettings)}) — масштаб не меняется", this);
            _missingSettingsLogged = true;
            return false;
        }

        private static float Signed(float current, float scale) => current < 0 ? -scale : scale;
    }
}
