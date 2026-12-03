using Spine;
using Spine.Unity;
using UnityEngine;
using Vortex.Sdk.EffectSpawnSystem.Components;
using Vortex.Unity.EditorTools.Attributes;
using AnimationState = Spine.AnimationState;

namespace Vortex.SpineExtensions.Effects
{
    /// <summary>
    /// Конец эффекта по завершении анимации Spine: первое событие <c>Complete</c> на канале <see cref="channel"/>
    /// скелета <see cref="skeleton"/> после включения хэндлера возвращает эффект в пул (<see cref="EffectView.Release"/>).
    /// Таймеров нет — только событие скелета. Для эффекта, который заканчивается только так, длительность
    /// <c>EffectView</c> ставится в 0 (без автозавершения).
    ///
    /// Анимацию скелета хэндлер не запускает — это забота держателя (например, <c>AnimationChainOnEnableHandler</c>).
    /// Ошибка настройки — лог при включении, эффект этим хэндлером не завершается
    /// </summary>
    public sealed class EffectReleaseOnSpineCompleteHandler : MonoBehaviour
    {
        [SerializeField, Tooltip("Эффект, который завершается. Пусто — подставляется EffectView родителей.")]
        private EffectView effect;

        [SerializeField, ClassFilter(typeof(IHasSkeletonDataAsset)),
         Tooltip("Скелет Spine (SkeletonGraphic или SkeletonAnimation), чьё завершение анимации заканчивает эффект.")]
        private Component skeleton;

        [SerializeField, Min(0), Tooltip("Канал (track) скелета, на котором ждём завершения анимации.")]
        private int channel;

        private AnimationState _state;

        private void OnValidate()
        {
            if (effect == null)
                effect = GetComponentInParent<EffectView>(true);
        }

        private void OnEnable()
        {
            if (effect == null)
            {
                Debug.LogError("[EffectReleaseOnSpineCompleteHandler] эффект (EffectView) не назначен.", this);
                return;
            }

            _state = skeleton != null ? SpineCompat.GetAnimationState(skeleton) : null;
            if (_state == null)
            {
                Debug.LogError("[EffectReleaseOnSpineCompleteHandler] у скелета нет состояния анимации (не назначен, " +
                               "не скелет Spine или данные не загружены).", this);
                return;
            }

            _state.Complete += OnComplete;
        }

        private void OnDisable() => Unsubscribe();

        private void OnComplete(TrackEntry entry)
        {
            if (entry.TrackIndex != channel)
                return;

            Unsubscribe();
            effect.Release();
        }

        private void Unsubscribe()
        {
            if (_state != null)
                _state.Complete -= OnComplete;
            _state = null;
        }
    }
}
