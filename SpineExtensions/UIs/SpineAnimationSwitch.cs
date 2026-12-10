using System;
using System.Linq;
using Sirenix.OdinInspector;
using Spine.Unity;
using UnityEngine;
using Vortex.Unity.EditorTools.Attributes;
using Vortex.Unity.UI.StateSwitcher;

namespace Vortex.SpineExtensions.UIs
{
    /// <summary>
    /// Переключение анимации для спайна. По умолчанию — сразу (<c>SetAnimation</c>); с <c>waitCycleEnd</c> — в очередь
    /// за текущей анимацией канала (<c>AddAnimation</c> с задержкой 0), пустой канал — сразу.
    /// </summary>
    [Serializable]
    public class SpineAnimationSwitch : StateItem
    {
        private const string None = "[NONE]";

        [SerializeField, ValueSelector("GetListAnimations")]
        private string animationName;

        [SerializeField, HideIf("@spine==null&&spineAnimation!=null")]
        private SkeletonGraphic spine;

        [SerializeField, HideIf("@spine!=null")]
        private SkeletonAnimation spineAnimation;

        [SerializeField, Range(0, 10)] private int channel = 0;
        [SerializeField] private bool loop = true;

        [SerializeField,
         Tooltip("Дождаться конца текущего цикла анимации канала (разовой — её конца): новая анимация встаёт в " +
                 "очередь Spine, смешивание заканчивается на конце цикла. Выключено — смена сразу.")]
        private bool waitCycleEnd;

        public override void Set() => SetAnimation();

        public override void DefaultState()
        {
            //Нет отключения на default
        }

        private void SetAnimation()
        {
            //У SkeletonGraphic состояние берётся независимо от версии Spine: в 4.3 его ведёт соседний компонент
            var graphicState = spine != null ? SpineCompat.GetAnimationState(spine) : null;
            if (graphicState != null && Apply(graphicState))
                SpineCompat.ApplyPose(spine);

            if (spineAnimation == null) return;

            //В 4.3 оба поля могут вести на один объект — тогда состояние у них общее и уже выставлено
            var animationState = spineAnimation.AnimationState;
            if (!ReferenceEquals(animationState, graphicState) && Apply(animationState))
                SpineCompat.ApplyPose(spineAnimation);
        }

        /// <summary>
        /// Поставить анимацию в состояние. <c>true</c> — поставлена сразу: позу нужно применить в этом же кадре
        /// (состояние могли переключить уже после обновления скелетов — например, только что включив слой, — и
        /// кадр отрисовался бы в позе до анимации). <c>false</c> — встала в очередь за текущей
        /// </summary>
        private bool Apply(Spine.AnimationState state)
        {
            var current = waitCycleEnd ? SpineCompat.GetTrack(state, channel) : null;
            if (current != null)
            {
                //Ожидающая постановка прошлого переключения заменяется: побеждает последняя
                state.ClearNext(current);
                //Задержка 0: точка смены — конец текущего цикла (у разовой — её конец) минус микс
                if (animationName != None)
                    state.AddAnimation(channel, animationName, loop, 0);
                else
                    state.AddEmptyAnimation(channel, 0, 0);
                return false;
            }

            if (animationName != None)
                state.SetAnimation(channel, animationName, loop);
            else
                state.SetEmptyAnimation(channel, 0);
            return true;
        }

#if UNITY_EDITOR


        public override bool IsValid()
        {
            if (spine == null && spineAnimation == null) return false;

            var animations = GetListAnimations();
            // Спайн выбран, но анимаций у него нет (данные скелета не заданы или пусты) — выбирать не из чего,
            // это не ошибка настройки состояния (напр. шаблон катсцены до назначения SkeletonData)
            if (animations.Length <= 1)
                return true;

            return animations.Contains(animationName);
        }

        public override string DropDownItemName => "Switch Spine Animation";
        public override string DropDownGroupName => "Animator Control";

        public override StateItem Clone()
        {
            return new SpineAnimationSwitch
            {
                animationName = animationName,
                spine = spine,
                spineAnimation = spineAnimation,
                channel = channel,
                loop = loop,
                waitCycleEnd = waitCycleEnd
            };
        }

        private string[] GetListAnimations()
        {
            var data = spine != null
                ? spine.SkeletonData
                : spineAnimation != null
                    ? spineAnimation.SkeletonDataAsset?.GetSkeletonData(true)
                    : null;

            if (data == null)
                return Array.Empty<string>();
            var res = data.Animations.Select(s => s.Name).ToList();
            res.Insert(0, None);
            return res.ToArray();
        }

#endif
    }
}