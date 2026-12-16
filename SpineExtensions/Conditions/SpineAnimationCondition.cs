using System;
using System.Linq;
using Sirenix.OdinInspector;
using Spine;
using Spine.Unity;
using UnityEngine;
using Vortex.Unity.ConditionsLogic.Model;
using Vortex.Unity.EditorTools.Attributes;
using AnimationState = Spine.AnimationState;

namespace Vortex.SpineExtensions.Conditions
{
    /// <summary>
    /// Условие по анимации скелета Spine на канале (track): режим <see cref="SpineAnimationConditionMode.OnChannel"/> —
    /// эта анимация сейчас стоит на канале; <see cref="SpineAnimationConditionMode.CompletedSinceSubscription"/> —
    /// с момента подписки (<see cref="InitListeners"/>) эта анимация завершила цикл на канале (событие Spine
    /// <c>Complete</c>). Обращение к Spine — через <see cref="SpineCompat"/>.
    /// </summary>
    /// <remarks>
    /// Никого не будит: перепроверку делает владелец условия. Режим «завершилась с момента подписки» осмыслен только
    /// в группах с подпиской; в разовой группе подписки нет — <see cref="Check"/> всегда <c>false</c>.
    /// Признак сбрасывается при каждом <see cref="InitListeners"/>. Нет состояния анимации — ошибка в лог.
    /// </remarks>
    [Serializable]
    public sealed class SpineAnimationCondition : UnityConditionLogic
    {
        private const string LogTag = "[SpineAnimationCondition]";

        [SerializeField, HideIf("@spine==null&&spineAnimation!=null")]
        private SkeletonGraphic spine;

        [SerializeField, HideIf("@spine!=null")]
        private SkeletonAnimation spineAnimation;

        [SerializeField, Range(0, 10), Tooltip("Канал (track) анимации.")]
        private int channel;

        [SerializeField, ValueSelector("GetListAnimations"), Tooltip("Анимация.")]
        private string animationName;

        [SerializeField, InfoBox("$GetModeInfo")]
        private SpineAnimationConditionMode mode;

        /// <summary>Состояние анимации, на чьё событие <c>Complete</c> подписано условие; null — подписки нет.</summary>
        private AnimationState _subscribed;

        /// <summary>Анимация завершилась на канале с момента подписки.</summary>
        private bool _completed;

        /// <summary>Об отсутствии состояния анимации уже сообщено — до следующей подписки или появления состояния.</summary>
        private bool _missingStateLogged;

        private Component Skeleton => spine != null ? spine : spineAnimation;

        /// <inheritdoc />
        public override bool Check()
        {
            if (mode == SpineAnimationConditionMode.CompletedSinceSubscription)
                return _completed;

            var state = GetState();
            if (state == null)
                return false;
            var track = SpineCompat.GetTrack(state, channel);
            return track != null && !track.IsEmptyAnimation && track.Animation.Name == animationName;
        }

        /// <inheritdoc />
        public override void InitListeners()
        {
            DisposeListeners();
            _completed = false;
            _missingStateLogged = false;
            if (mode != SpineAnimationConditionMode.CompletedSinceSubscription)
                return;

            var state = GetState();
            if (state == null)
                return;
            state.Complete += OnComplete;
            _subscribed = state;
        }

        /// <inheritdoc />
        public override void DisposeListeners()
        {
            if (_subscribed == null)
                return;
            _subscribed.Complete -= OnComplete;
            _subscribed = null;
        }

        private void OnComplete(TrackEntry entry)
        {
            if (entry.TrackIndex == channel && entry.Animation.Name == animationName)
                _completed = true;
        }

        /// <summary>
        /// Состояние анимации скелета; нет — ошибка в лог (один раз до следующей подписки или появления состояния),
        /// <c>null</c>.
        /// </summary>
        private AnimationState GetState()
        {
            var skeleton = Skeleton;
            var state = skeleton != null ? SpineCompat.GetAnimationState(skeleton) : null;
            if (state != null)
            {
                _missingStateLogged = false;
                return state;
            }

            if (!_missingStateLogged)
            {
                _missingStateLogged = true;
                Debug.LogError($"{LogTag} нет состояния анимации (скелет не назначен или данные не загружены). " +
                               $"Канал {channel}, анимация «{animationName}».", skeleton);
            }

            return null;
        }

#if UNITY_EDITOR
        private string GetModeInfo() => mode == SpineAnimationConditionMode.OnChannel
            ? "Стоит на канале: истинно, пока эта анимация — текущая на канале."
            : "Завершилась с момента подписки: истинно, если после InitListeners эта анимация завершила цикл на " +
              "канале. Никого не будит; в разовой группе без подписки всегда ложно.";

        private string[] GetListAnimations()
        {
            var data = spine != null
                ? spine.SkeletonData
                : spineAnimation != null
                    ? spineAnimation.SkeletonDataAsset?.GetSkeletonData(true)
                    : null;

            return data == null ? new string[0] : data.Animations.Select(a => a.Name).ToArray();
        }
#endif
    }

    /// <summary>Режим <see cref="SpineAnimationCondition"/>.</summary>
    public enum SpineAnimationConditionMode
    {
        /// <summary>Анимация сейчас стоит на канале.</summary>
        OnChannel,

        /// <summary>Анимация завершила цикл на канале с момента подписки.</summary>
        CompletedSinceSubscription
    }
}
