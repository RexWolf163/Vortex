using System;
using System.Linq;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Unity.ConditionsLogic.Model;

namespace Vortex.SpineExtensions.UIs
{
    /// <summary>
    /// Ветка цепочки <see cref="SpineAnimationSequenceSwitch"/> — данные: условия выбора, шаги и цикл последнего шага.
    /// <list type="bullet">
    /// <item>Ветки проверяются по порядку один раз при включении состояния, по исходному состоянию канала; играет первая,
    /// чьи условия выполнены.</item>
    /// <item>Ветка без шагов — ничего не играть: цепочка сразу завершается (колбек цепочки — в конце кадра).</item>
    /// </list>
    /// </summary>
    [Serializable, HideReferenceObjectPicker]
    public sealed class SpineSequenceBranch
    {
        [SerializeField, Tooltip("Для людей — на логику не влияет.")]
        private string name;

        [SerializeField, Tooltip("Условия выбора ветки: проверяются один раз при включении состояния.")]
        private OneShotConditions conditions = new();

        [SerializeField, OnInspectorGUI("BindSteps", false),
         Tooltip("Шаги ветки по порядку. Пусто — ничего не играть, цепочка сразу завершается.")]
        private SpineSequenceStep[] steps = new SpineSequenceStep[0];

        [SerializeField, Tooltip("Последний шаг в цикле. Выключено — застывает на последнем кадре.")]
        private bool loopLast = true;

        /// <summary>Условия выбора ветки</summary>
        public OneShotConditions Conditions => conditions;

        /// <summary>Шаги ветки</summary>
        public SpineSequenceStep[] Steps => steps;

        /// <summary>Последний шаг в цикле</summary>
        public bool LoopLast => loopLast;

#if UNITY_EDITOR
        /// <summary>Владелец — источник имён анимаций для выпадашек шагов. Назначается владельцем при отрисовке</summary>
        internal SpineAnimationSequenceSwitch Owner;

        private void BindSteps()
        {
            foreach (var step in steps)
                if (step != null)
                    step.Owner = Owner;
        }

        /// <summary>
        /// Копия ветки для клонирования элемента свитчера. Условия не копируются: их элементы — [SerializeReference],
        /// общая ссылка склеила бы условия двух состояний
        /// </summary>
        internal SpineSequenceBranch Clone() =>
            new()
            {
                name = name,
                steps = steps.Select(step => step.Clone()).ToArray(),
                loopLast = loopLast
            };
#endif
    }
}
