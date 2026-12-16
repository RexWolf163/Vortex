using System;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;
using Vortex.Unity.EditorTools.Attributes;

namespace Vortex.SpineExtensions.UIs
{
    /// <summary>
    /// Шаг цепочки <see cref="SpineAnimationSequenceSwitch"/> — данные: анимация, время шага и колбек его окончания.
    /// <list type="bullet">
    /// <item>Время 0 — шаг заканчивается по событию Spine <c>Complete</c> своей анимации (у последнего шага — конец
    /// первого цикла); окончание обрабатывается в ближайшем <c>LateUpdate</c> <c>TimeController</c>, вне
    /// рассылки событий Spine.</item>
    /// <item>Время больше 0 — шаг заканчивается через столько секунд от своего старта (таймер; на паузе игры отсчёт
    /// заморожен).</item>
    /// <item>По окончании шага ставится следующий шаг, затем вызывается <see cref="OnComplete"/>; у последнего шага —
    /// <see cref="OnComplete"/>, затем колбек цепочки. В сорванной или отменённой цепочке не вызывается.</item>
    /// </list>
    /// </summary>
    [Serializable, HideReferenceObjectPicker]
    public sealed class SpineSequenceStep
    {
        [SerializeField, ValueSelector("GetListAnimations"), Tooltip("Анимация шага.")]
        private string animation;

        [SerializeField, Min(0),
         Tooltip("Время шага. 0 — до конца анимации (у последнего шага — конец первого цикла); больше 0 — " +
                 "столько секунд от старта шага, на паузе игры отсчёт заморожен.")]
        private float duration;

        [SerializeField, Tooltip("Вызывается по окончании шага, после старта следующего шага.")]
        private UnityEvent onComplete = new();

        /// <summary>Имя анимации шага</summary>
        public string Animation => animation;

        /// <summary>Время шага, секунды; 0 — до конца анимации, по событию Spine</summary>
        public float Duration => duration;

        /// <summary>Колбек окончания шага</summary>
        public UnityEvent OnComplete => onComplete;

#if UNITY_EDITOR
        /// <summary>
        /// Владелец шага — источник имён анимаций для выпадашки. Назначается владельцем при отрисовке инспектора
        /// </summary>
        internal SpineAnimationSequenceSwitch Owner;

        private string[] GetListAnimations() =>
            Owner != null ? Owner.GetListAnimations() : Array.Empty<string>();

        /// <summary>
        /// Копия шага для клонирования элемента свитчера. Колбек копируется ссылкой, как в <c>EventFire.Clone</c>
        /// </summary>
        internal SpineSequenceStep Clone() =>
            new() { animation = animation, duration = duration, onComplete = onComplete };
#endif
    }
}
