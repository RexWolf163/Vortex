using Spine;
using Spine.Unity;
using UnityEngine;
using Vortex.Unity.EditorTools.Attributes;
using AnimationState = Spine.AnimationState;

namespace Vortex.SpineExtensions.UIs
{
    /// <summary>
    /// Включение объекта по завершении анимации Spine: при включении хэндлера выключает <see cref="target"/>, ждёт
    /// первое событие <c>Complete</c> на канале <see cref="channel"/> скелета <see cref="skeleton"/> и через
    /// <see cref="delay"/> секунд (игровое время, как у скелета) включает <see cref="target"/>. Один раз за включение.
    ///
    /// Хэндлер — единственный, кто управляет активностью <see cref="target"/>: сам выключает его при каждом включении,
    /// поэтому объект из пула не начинает цикл включённым. Анимацию скелета хэндлер не запускает — это забота держателя
    /// (например, <c>AnimationChainOnEnableHandler</c>). Выключение хэндлера до срабатывания отменяет ожидание
    /// </summary>
    public sealed class ActivateOnSpineCompleteHandler : MonoBehaviour
    {
        [SerializeField, ClassFilter(typeof(IHasSkeletonDataAsset)),
         Tooltip("Скелет Spine (SkeletonGraphic или SkeletonAnimation), чьё завершение анимации ждём.")]
        private Component skeleton;

        [SerializeField, Min(0), Tooltip("Канал (track) скелета, на котором ждём завершения анимации.")]
        private int channel;

        [SerializeField, Min(0), Tooltip("Задержка после завершения анимации, секунды игрового времени.")]
        private float delay;

        [SerializeField, Tooltip("Объект, который включается. При включении хэндлера выключается.")]
        private GameObject target;

        private AnimationState _state;

        /// <summary>Анимация завершилась, идёт отсчёт задержки</summary>
        private bool _counting;

        /// <summary>Остаток задержки, секунды</summary>
        private float _left;

        private void OnEnable()
        {
            _counting = false;
            if (target == null)
            {
                Debug.LogError("[ActivateOnSpineCompleteHandler] объект для включения не назначен.", this);
                return;
            }

            if (target.activeSelf)
                target.SetActive(false);

            _state = skeleton != null ? SpineCompat.GetAnimationState(skeleton) : null;
            if (_state == null)
            {
                Debug.LogError("[ActivateOnSpineCompleteHandler] у скелета нет состояния анимации (не назначен, " +
                               "не скелет Spine или данные не загружены).", this);
                return;
            }

            _state.Complete += OnComplete;
        }

        private void OnDisable()
        {
            Unsubscribe();
            _counting = false;
        }

        private void Update()
        {
            if (!_counting)
                return;

            _left -= Time.deltaTime;
            if (_left <= 0f)
                Activate();
        }

        private void OnComplete(TrackEntry entry)
        {
            if (entry.TrackIndex != channel)
                return;

            Unsubscribe();
            if (delay <= 0f)
            {
                Activate();
                return;
            }

            _left = delay;
            _counting = true;
        }

        private void Activate()
        {
            _counting = false;
            target.SetActive(true);
        }

        private void Unsubscribe()
        {
            if (_state != null)
                _state.Complete -= OnComplete;
            _state = null;
        }
    }
}
