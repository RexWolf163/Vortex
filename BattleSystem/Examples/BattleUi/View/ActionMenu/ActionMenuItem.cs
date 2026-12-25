using System;
using UnityEngine;
using Vortex.Unity.UI.Misc;
using Vortex.Unity.UI.TweenerSystem;

namespace Vortex.BattleSystem.Examples.BattleUi.View.ActionMenu
{
    /// <summary>
    /// Враппер пункта меню действий: раскрытие и поза пункта. Раскладкой управляет <see cref="ActionMenuOrchestrator"/>.
    /// <list type="bullet">
    /// <item>Раскрыт (<see cref="Expanded"/>) — пункт запрошен (<see cref="Show"/>) и есть данные: хранилища нет или в нём
    /// есть данные (<see cref="storage"/>). Пустое хранилище — пункт не раскрывается, хоть и запрошен.</item>
    /// <item>Показ — <see cref="showTweener"/> (Forward / Back), обычно прозрачность <c>CanvasGroup</c> содержимого с
    /// выключением в начальной точке. Твиннер не должен управлять RectTransform враппера — его двигает враппер.</item>
    /// <item>Позиция в зоне кнопок — цель по Y от оркестратора, к ней враппер доезжает плавно; раскрывающийся пункт встаёт
    /// в цель сразу. Сдвиг по X и доворот по Z — от текущей позиции по Y (окружность оркестратора), каждый кадр: пункт
    /// идёт по окружности и следует за её центром.</item>
    /// <item>Высота пункта для раскладки — высота его RectTransform (<see cref="Height"/>).</item>
    /// <item>Запрос и данные применяются в <c>LateUpdate</c>: «спрятать» и «показать» в одном кадре не мигают.</item>
    /// </list>
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class ActionMenuItem : MonoBehaviour
    {
        /// <summary>
        /// Показ пункта: Forward — раскрыть, Back — спрятать
        /// </summary>
        [SerializeField] private TweenerHub showTweener;

        /// <summary>
        /// Данные пункта (например, способность). Не задано — пункт раскрывается по запросу всегда
        /// </summary>
        [SerializeField] private DataStorage storage;

        /// <summary>
        /// Раскрытость сменилась — раскладку нужно пересчитать
        /// </summary>
        public event Action OnExpandedChanged;

        private RectTransform _rect;
        private RectTransform Rect => _rect ??= (RectTransform)transform;

        /// <summary>
        /// Пункт запрошен к показу
        /// </summary>
        private bool _wanted;

        /// <summary>
        /// Время (unscaled), с которого запрошенный пункт можно раскрыть — задержка лесенки
        /// </summary>
        private float _showAt;

        /// <summary>
        /// Твиннер показа в Forward
        /// </summary>
        private bool _shown;

        private bool _lastExpanded;

        private float _targetY;
        private float _velocityY;
        private float _smoothTime = 0.15f;

        /// <summary>
        /// Поза от позиции по Y в зоне: x — сдвиг по X, y — доворот по Z; не задана — по центру без доворота
        /// </summary>
        private Func<float, Vector2> _poseAt;

        /// <summary>
        /// Пункт раскрыт или раскрывается: запрошен и есть данные. По нему оркестратор раскладывает зону
        /// </summary>
        public bool Expanded => _wanted && HasData;

        private bool HasData => storage == null || storage.GetData<object>() != null;

        /// <summary>
        /// Хранилище данных пункта; нет — <c>null</c>
        /// </summary>
        public DataStorage Storage => storage;

        /// <summary>
        /// Высота пункта для раскладки — высота его RectTransform
        /// </summary>
        public float Height => Rect.rect.height;

        private void OnEnable()
        {
            if (storage != null)
                storage.OnUpdateLink += OnDataChanged;
            showTweener.Back(true);
            _shown = false;
        }

        private void OnDisable()
        {
            if (storage != null)
                storage.OnUpdateLink -= OnDataChanged;
        }

        /// <summary>
        /// Запросить показ; раскроется через <paramref name="delay"/> секунд, если есть данные. Уже показанный —
        /// остаётся показанным без задержки
        /// </summary>
        public void Show(float delay = 0f)
        {
            if (!_wanted)
                _showAt = Time.unscaledTime + delay;
            _wanted = true;
            NotifyIfChanged();
        }

        /// <summary>
        /// Снять запрос показа: пункт прячется
        /// </summary>
        public void Hide()
        {
            _wanted = false;
            NotifyIfChanged();
        }

        /// <summary>
        /// Цель позиции по Y в зоне кнопок; <paramref name="smoothTime"/> — время доезда, <paramref name="poseAt"/> — сдвиг
        /// по X и доворот по Z от позиции по Y
        /// </summary>
        public void SetTarget(float y, float smoothTime, Func<float, Vector2> poseAt)
        {
            _targetY = y;
            _smoothTime = smoothTime;
            _poseAt = poseAt;
            if (!_shown)
                SnapToTarget();
        }

        private void OnDataChanged() => NotifyIfChanged();

        private void NotifyIfChanged()
        {
            var expanded = Expanded;
            if (expanded == _lastExpanded)
                return;
            _lastExpanded = expanded;
            OnExpandedChanged?.Invoke();
        }

        private void LateUpdate()
        {
            if (Expanded)
            {
                if (!_shown && Time.unscaledTime >= _showAt)
                {
                    SnapToTarget();
                    showTweener.Forward();
                    _shown = true;
                }
            }
            else if (_shown)
            {
                showTweener.Back();
                _shown = false;
            }

            if (_shown)
                MoveToTarget();
        }

        private void MoveToTarget() =>
            ApplyPose(Mathf.SmoothDamp(Rect.anchoredPosition.y, _targetY, ref _velocityY, _smoothTime, Mathf.Infinity,
                Time.unscaledDeltaTime));

        private void SnapToTarget()
        {
            _velocityY = 0f;
            ApplyPose(_targetY);
        }

        /// <summary>
        /// Поставить пункт на высоту <paramref name="y"/>: сдвиг по X и доворот по Z — по позе от этой высоты
        /// </summary>
        private void ApplyPose(float y)
        {
            var pose = _poseAt?.Invoke(y) ?? Vector2.zero;
            Rect.anchoredPosition = new Vector2(pose.x, y);
            Rect.localRotation = Quaternion.Euler(0f, 0f, pose.y);
        }
    }
}
