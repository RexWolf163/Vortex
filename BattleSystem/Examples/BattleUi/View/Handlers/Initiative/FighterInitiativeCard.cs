using System;
using Vortex.BattleSystem.Examples.BattleUi.View.Show;
using UnityEngine;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.Core.Extensions.ReactiveValues;
using Vortex.Unity.EditorTools.Attributes;
using Vortex.Unity.UI.Attributes;
using Vortex.Unity.UI.Misc;
using Vortex.Unity.UI.StateSwitcher;
using Vortex.Unity.UI.TweenerSystem.UniTaskTweener;

namespace Vortex.BattleSystem.Examples.BattleUi.View.Handlers.Initiative
{
    /// <summary>
    /// Карточка ленты ходов (<see cref="FighterInitiativePool"/>). Отдаёт бойца своим представлениям через
    /// <see cref="DataStorage"/> (<see cref="PawnShowData"/>), сама едет к точке своей позиции по <see cref="moveCurve"/>
    /// при каждой её смене, переключает состояние Активен / Ждёт / Нокаут — нокаут по здоровью на экране
    /// (<see cref="BattleShowBus.GetShownHealth"/>). Удаляет себя по <see cref="TryRemoveSelf"/>, только пока не
    /// зафиксирована. Переиспользуется владельцем
    /// </summary>
    public class FighterInitiativeCard : MonoBehaviour
    {
        [SerializeField, AutoLink] private DataStorage storage;

        [SerializeField, StateSwitcher(typeof(InitiativeCardState))]
        private UIStateSwitcher stateSwitcher;

        /// <summary>
        /// Кривая движения к точке позиции (время и значение — 0..1)
        /// </summary>
        [SerializeField] private AnimationCurve moveCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

        [SerializeField, Min(0)] private float moveDuration = 0.3f;

        /// <summary>
        /// Масштаб по удалению от центральной точки ленты: время кривой 0..1 — удаление от 0 до
        /// <see cref="scaleDistance"/>, значение — масштаб карточки. Дальше <see cref="scaleDistance"/> — значение в 1
        /// </summary>
        [SerializeField] private AnimationCurve scaleCurve = AnimationCurve.Constant(0, 1, 1);

        /// <summary>
        /// Удаление от центральной точки (в единицах родителя карточки), на котором кривая масштаба доходит до 1.
        /// 0 — масштаб не меняется
        /// </summary>
        [SerializeField, Min(0)] private float scaleDistance;

        /// <summary>
        /// Группа, прозрачностью которой управляет <see cref="alphaCurve"/>
        /// </summary>
        [SerializeField] private CanvasGroup canvasGroup;

        /// <summary>
        /// Прозрачность по удалению от центральной точки ленты: время кривой 0..1 — удаление от 0 до
        /// <see cref="alphaDistance"/>, значение — <see cref="CanvasGroup.alpha"/>. Дальше <see cref="alphaDistance"/> —
        /// значение в 1
        /// </summary>
        [SerializeField] private AnimationCurve alphaCurve = AnimationCurve.Constant(0, 1, 1);

        /// <summary>
        /// Удаление от центральной точки (в единицах родителя карточки), на котором кривая прозрачности доходит до 1.
        /// 0 или нет <see cref="canvasGroup"/> — прозрачность не меняется
        /// </summary>
        [SerializeField, Min(0)] private float alphaDistance;

        private readonly AsyncTween _move = new();

        private IntData _position;
        private Func<int, Vector3> _pointOf;
        private Transform _center;
        private Action<FighterInitiativeCard> _removeSelf;
        private ExamplePawn _pawn;
        private bool _isActive;

        /// <summary>
        /// Карточка зафиксирована: её ход уже начался — самоудаление не работает
        /// </summary>
        private bool _isFixed;

        /// <summary>
        /// Боец карточки пал — на экране у него нет здоровья
        /// </summary>
        internal bool IsKnockout => BattleShowBus.GetShownHealth(_pawn) <= 0;

        /// <summary>
        /// Привязка к бойцу и позиции. Карточка встаёт на точку позиции сразу, без движения
        /// </summary>
        /// <param name="pointOf">Точка позиции</param>
        /// <param name="center">Центральная точка ленты — от неё считаются масштаб и прозрачность</param>
        /// <param name="removeSelf">Удаление карточки владельцем</param>
        internal void Bind(ExamplePawn pawn, IntData position, Func<int, Vector3> pointOf, Transform center,
            Action<FighterInitiativeCard> removeSelf)
        {
            _pawn = pawn;
            _position = position;
            _pointOf = pointOf;
            _center = center;
            _removeSelf = removeSelf;
            _isFixed = false;
            _isActive = false;

            transform.position = pointOf(position.Value);
            ApplyDistanceEffects();
            storage.SetData(new PawnShowData(pawn));
            gameObject.SetActive(true);

            _position.OnUpdate += MoveTo;
            BattleShowBus.OnShownChanged += RefreshState;
            RefreshState();
        }

        /// <summary>
        /// Отвязка: движение останавливается, подписки снимаются, карточка выключается до переиспользования
        /// </summary>
        internal void Unbind()
        {
            _move.Kill();
            _position.OnUpdate -= MoveTo;
            BattleShowBus.OnShownChanged -= RefreshState;

            _position = null;
            _pointOf = null;
            _center = null;
            _removeSelf = null;
            _pawn = null;
            gameObject.SetActive(false);
            storage.SetData(null);
        }

        /// <summary>
        /// Место хода карточки во времени: прошёл или идёт — карточка зафиксирована; идёт — состояние «Активен»
        /// </summary>
        /// <param name="past">Ход прошёл</param>
        /// <param name="active">Ход идёт</param>
        internal void SetTurn(bool past, bool active)
        {
            _isFixed = past || active;
            if (_isActive == active)
                return;
            _isActive = active;
            RefreshState();
        }

        /// <summary>
        /// Самоудаление карточки (с мягким заполнением её места соседями). Не работает для зафиксированной
        /// </summary>
        /// <returns><c>true</c> — карточка удалена</returns>
        public bool TryRemoveSelf()
        {
            if (_isFixed || _removeSelf == null)
                return false;
            _removeSelf(this);
            return true;
        }

        private void MoveTo(int position) =>
            _move.SetMove(transform, _pointOf(position), moveDuration)
                .SetEase(moveCurve)
                .OnUpdate(_ => ApplyDistanceEffects())
                .OnComplete(ApplyDistanceEffects)
                .Run();

        /// <summary>
        /// Масштаб (<see cref="scaleCurve"/>) и прозрачность (<see cref="alphaCurve"/>) по текущему удалению
        /// от центральной точки ленты
        /// </summary>
        private void ApplyDistanceEffects()
        {
            if (_center == null)
                return;

            var distance = DistanceToCenter();
            if (scaleDistance > 0)
            {
                var scale = scaleCurve.Evaluate(Mathf.Clamp01(distance / scaleDistance));
                transform.localScale = new Vector3(scale, scale, scale);
            }

            if (alphaDistance > 0 && canvasGroup != null)
                canvasGroup.alpha = alphaCurve.Evaluate(Mathf.Clamp01(distance / alphaDistance));
        }

        /// <summary>
        /// Удаление от центральной точки ленты в единицах родителя карточки
        /// </summary>
        private float DistanceToCenter()
        {
            var parent = transform.parent;
            var offset = parent != null
                ? parent.InverseTransformPoint(transform.position) - parent.InverseTransformPoint(_center.position)
                : transform.position - _center.position;
            return offset.magnitude;
        }

        private void RefreshState()
        {
            var state = IsKnockout
                ? InitiativeCardState.Knockout
                : _isActive
                    ? InitiativeCardState.Active
                    : InitiativeCardState.Wait;
            stateSwitcher.Set(state);
        }

        private void OnDestroy()
        {
            _move.Kill();
            BattleShowBus.OnShownChanged -= RefreshState;
        }
    }
}
