using Sirenix.OdinInspector;
using Spine.Unity;
using UnityEngine;
using Vortex.Sdk.Choreography.Handlers;

namespace Vortex.SpineExtensions.UIs
{
    /// <summary>Когда <see cref="SpineChannelClear"/> очищает каналы.</summary>
    public enum SpineChannelClearMoment
    {
        /// <summary>При включении слоя (входе в точку).</summary>
        OnEnter = 0,

        /// <summary>При выключении слоя (выходе из точки) — остановить, например, зацикленный эффект слоя.</summary>
        OnExit = 1,

        /// <summary>И при включении, и при выключении слоя.</summary>
        OnEnterAndExit = 2
    }

    /// <summary>
    /// Компонент слоя точки хореографии: очищает каналы скелета Spine — пустая анимация (сразу или с затуханием),
    /// ключи анимаций возвращаются к позе настройки. Момент — при включении слоя, при выключении или оба раза
    /// (<see cref="moment"/>): при выключении — чтобы остановить зацикленную анимацию слоя (аура эффектов и т.п.),
    /// которую последовательность при выходе из точки не трогает. Мгновенное действие: этап не держит.
    /// </summary>
    /// <remarks>
    /// Скелет без состояния анимации (данные не загружены) при включении слоя — ошибка в лог, ничего не делается; при
    /// выключении (в т.ч. выгрузка сцены, скелет уже уничтожен) — молча ничего.
    /// </remarks>
    public sealed class SpineChannelClear : ChoreographyStageItem
    {
        [SerializeField, HideIf("@spine==null&&spineAnimation!=null")]
        private SkeletonGraphic spine;

        [SerializeField, HideIf("@spine!=null")]
        private SkeletonAnimation spineAnimation;

        [SerializeField, Tooltip("Каналы (track), которые очищаются.")]
        private int[] channels = { 0 };

        [SerializeField, InfoBox("$GetMomentInfo")]
        [Tooltip("Когда очищать каналы: при входе в точку, при выходе из неё или оба раза.")]
        private SpineChannelClearMoment moment = SpineChannelClearMoment.OnEnter;

        [SerializeField, Min(0), Tooltip("Затухание текущей анимации канала, секунды; 0 — сразу (поза настройки " +
                                         "в этом же кадре).")]
        private float mixSeconds;

        /// <inheritdoc />
        protected override bool CanHoldStage => false;

        /// <inheritdoc />
        protected override void Begin()
        {
            if (moment != SpineChannelClearMoment.OnExit)
                Clear(true);
        }

        /// <inheritdoc />
        protected override void End()
        {
            if (moment != SpineChannelClearMoment.OnEnter)
                Clear(false);
        }

        // Пустая анимация в каналах; без затухания — поза сразу. Нет состояния — ошибка (только при входе).
        private void Clear(bool logMissing)
        {
            Component skeleton = spine != null ? spine : spineAnimation;
            var state = skeleton != null ? SpineCompat.GetAnimationState(skeleton) : null;
            if (state == null)
            {
                if (logMissing)
                    Debug.LogError($"[SpineChannelClear] «{name}»: нет скелета или его состояния анимации — каналы " +
                                   "не очищены.", this);
                return;
            }

            foreach (var channel in channels)
                state.SetEmptyAnimation(channel, mixSeconds);
            if (mixSeconds <= 0f)
                SpineCompat.ApplyPose(skeleton);
        }

#if UNITY_EDITOR
        private string GetMomentInfo() => moment switch
        {
            SpineChannelClearMoment.OnExit =>
                "Очищает каналы при выходе из точки (выключении слоя) — останавливает зацикленную анимацию слоя.",
            SpineChannelClearMoment.OnEnterAndExit => "Очищает каналы при входе в точку и при выходе из неё.",
            _ => "Очищает каналы при входе в точку (включении слоя)."
        };
#endif
    }
}
