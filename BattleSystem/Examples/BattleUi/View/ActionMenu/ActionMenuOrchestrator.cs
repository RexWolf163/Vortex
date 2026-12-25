using System.Collections.Generic;
using UnityEngine;
using Vortex.Unity.AppSystem.System.TimeSystem;
using Vortex.Unity.UI.TweenerSystem.UniTaskTweener;

namespace Vortex.BattleSystem.Examples.BattleUi.View.ActionMenu
{
    /// <summary>
    /// Оркестратор меню действий: въезд дуги при включении, показ наборов пунктов и эластичная раскладка зоны кнопок.
    /// <list type="bullet">
    /// <item>Въезд дуги (<see cref="OnEnable"/>): <see cref="decor"/> едет из позы со сдвигом <see cref="introOffset"/>
    /// в свою, масштаб и прозрачность — от <see cref="introScaleFrom"/> / <see cref="introAlphaFrom"/> до 1.</item>
    /// <item>Наборы пунктов (<see cref="Show"/> / <see cref="Hide"/>) — их зовут элементы свитчера уровней. Пункты набора
    /// раскрываются лесенкой: каждый следующий раскрывающийся — позже на <see cref="showStagger"/>.</item>
    /// <item>Раскладка по вертикали — раскрытые пункты <see cref="items"/> по их порядку, стопкой с учётом высоты каждого
    /// (<see cref="ActionMenuItem.Height"/>): зазор между соседними = (высота <see cref="zone"/> − сумма высот) / (N − 1)
    /// в пределах <see cref="minGap"/>…<see cref="maxGap"/>, набор по центру зоны. Пункты доезжают до мест по Y за
    /// <see cref="poseSmoothTime"/>. Пересчёт — раз в конце кадра, после всех смен раскрытости.</item>
    /// <item>Окружность (<see cref="PoseAt"/>): пункт держится на расстоянии <see cref="radius"/> от центра
    /// <see cref="circleCenter"/> — по текущей позиции по Y считаются сдвиг по X (правая половина окружности) и
    /// доворот по Z (угол на окружности: выше центра — против часовой). Центр — каждый кадр: лежит внутри дуги — кнопки
    /// следуют за её позой. Пункт дальше радиуса по вертикали — у края окружности (±90°). Центра нет или радиус 0 — по
    /// центру зоны без доворота.</item>
    /// </list>
    /// </summary>
    public class ActionMenuOrchestrator : MonoBehaviour
    {
        [Header("Въезд дуги")]
        [SerializeField] private RectTransform decor;

        [SerializeField] private CanvasGroup decorGroup;

        /// <summary>
        /// Сдвиг стартовой позы дуги от её места (слева — отрицательный X)
        /// </summary>
        [SerializeField] private Vector2 introOffset = new(-200f, 0f);

        [SerializeField, Range(0f, 1f)] private float introScaleFrom = 0.5f;

        [SerializeField, Range(0f, 1f)] private float introAlphaFrom = 0.5f;

        [SerializeField, Min(0f)] private float introDuration = 0.35f;

        [SerializeField] private AnimationCurve introCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        /// <summary>
        /// Эластичная зона: пункты раскладываются по её высоте, по центру. Пункты — её дети с якорями в её центре
        /// </summary>
        [Header("Зона кнопок")]
        [SerializeField] private RectTransform zone;

        /// <summary>
        /// Пункты по порядку сверху вниз
        /// </summary>
        [SerializeField] private ActionMenuItem[] items = new ActionMenuItem[0];

        /// <summary>
        /// Наименьший зазор между соседними пунктами (между краями)
        /// </summary>
        [SerializeField, Min(0f)] private float minGap;

        /// <summary>
        /// Наибольший зазор между соседними пунктами (между краями)
        /// </summary>
        [SerializeField, Min(0f)] private float maxGap = 50f;

        /// <summary>
        /// Центр окружности, по которой стоят пункты
        /// </summary>
        [Header("Окружность")]
        [SerializeField] private Transform circleCenter;

        /// <summary>
        /// Радиус окружности: расстояние пунктов от центра (в единицах зоны)
        /// </summary>
        [SerializeField, Min(0f)] private float radius = 1000f;

        /// <summary>
        /// Время доезда пункта до нового места (доворот следует за позицией)
        /// </summary>
        [SerializeField, Min(0f)] private float poseSmoothTime = 0.15f;

        /// <summary>
        /// Задержка раскрытия каждого следующего пункта набора
        /// </summary>
        [SerializeField, Min(0f)] private float showStagger = 0.05f;

        private Vector2 _decorPos;
        private Vector3 _decorScale;
        private bool _decorCaptured;

        private readonly AsyncTween _intro = new();
        private readonly List<ActionMenuItem> _expanded = new();

        private void Awake() => CaptureDecor();

        private void OnEnable()
        {
            foreach (var item in items)
                if (item != null)
                    item.OnExpandedChanged += RequestLayout;
            PlayIntro();
            Layout();
        }

        private void OnDisable()
        {
            foreach (var item in items)
                if (item != null)
                    item.OnExpandedChanged -= RequestLayout;
            TimeController.RemoveCall(this);
            _intro.Kill();
            ApplyIntro(1f);
        }

        /// <summary>
        /// Показать набор пунктов лесенкой (по порядку <see cref="items"/>)
        /// </summary>
        public void Show(IReadOnlyList<ActionMenuItem> set)
        {
            var step = 0;
            foreach (var item in items)
                if (Contains(set, item))
                {
                    item.Show(step * showStagger);
                    if (item.Expanded)
                        step++;
                }
        }

        /// <summary>
        /// Спрятать набор пунктов
        /// </summary>
        public void Hide(IReadOnlyList<ActionMenuItem> set)
        {
            foreach (var item in set)
                if (item != null)
                    item.Hide();
        }

        private static bool Contains(IReadOnlyList<ActionMenuItem> set, ActionMenuItem item)
        {
            foreach (var entry in set)
                if (entry == item)
                    return true;
            return false;
        }

        #region Въезд дуги

        private void CaptureDecor()
        {
            if (_decorCaptured || decor == null)
                return;
            _decorPos = decor.anchoredPosition;
            _decorScale = decor.localScale;
            _decorCaptured = true;
        }

        private void PlayIntro()
        {
            CaptureDecor();
            if (decor == null)
                return;
            if (introDuration <= 0f || !Application.isPlaying)
            {
                ApplyIntro(1f);
                return;
            }

            ApplyIntro(0f);
            _intro.Set(() => 0f, ApplyIntro, 1f, introDuration)
                .SetEase(introCurve)
                .SetToken(destroyCancellationToken)
                .Run();
        }

        private void ApplyIntro(float k)
        {
            if (!_decorCaptured)
                return;
            decor.anchoredPosition = Vector2.LerpUnclamped(_decorPos + introOffset, _decorPos, k);
            decor.localScale = _decorScale * Mathf.LerpUnclamped(introScaleFrom, 1f, k);
            if (decorGroup != null)
                decorGroup.alpha = Mathf.LerpUnclamped(introAlphaFrom, 1f, k);
        }

        #endregion

        #region Раскладка

        private void RequestLayout() => TimeController.Accumulate(Layout, this);

        private void Layout()
        {
            if (zone == null)
                return;
            _expanded.Clear();
            var heights = 0f;
            foreach (var item in items)
                if (item != null && item.Expanded)
                {
                    _expanded.Add(item);
                    heights += item.Height;
                }

            var count = _expanded.Count;
            if (count == 0)
                return;

            var gap = count > 1 ? Mathf.Clamp((zone.rect.height - heights) / (count - 1), minGap, maxGap) : 0f;
            // Пункты привязаны к центру зоны: позиция — смещение от него. Стопка сверху вниз, по центру зоны
            var y = (heights + gap * (count - 1)) / 2f;
            foreach (var item in _expanded)
            {
                var height = item.Height;
                item.SetTarget(y - height / 2f, poseSmoothTime, PoseAt);
                y -= height + gap;
            }
        }

        /// <summary>
        /// Поза пункта на окружности по его позиции <paramref name="y"/> (от центра зоны): x — сдвиг по X, y — доворот по Z
        /// в градусах. Центра нет или радиус 0 — (0, 0)
        /// </summary>
        public Vector2 PoseAt(float y)
        {
            if (zone == null || circleCenter == null || radius <= 0f)
                return Vector2.zero;
            // Центр окружности в координатах пунктов: смещение от центра зоны
            var center = (Vector2)zone.InverseTransformPoint(circleCenter.position) - zone.rect.center;
            var sin = Mathf.Clamp((y - center.y) / radius, -1f, 1f);
            var cos = Mathf.Sqrt(1f - sin * sin);
            return new Vector2(center.x + cos * radius, Mathf.Asin(sin) * Mathf.Rad2Deg);
        }

        #endregion

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (Application.isPlaying && isActiveAndEnabled)
                RequestLayout();
        }
#endif
    }
}
