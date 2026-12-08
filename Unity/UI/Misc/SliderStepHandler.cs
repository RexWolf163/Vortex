using UnityEngine;
using UnityEngine.UI;
using Vortex.Unity.EditorTools.Attributes;

namespace Vortex.Unity.UI.Misc
{
    /// <summary>
    /// Пошаговое изменение связанного слайдера: <see cref="Up"/> / <see cref="Down"/> сдвигают значение на шаг
    /// <see cref="step"/> — долю диапазона или единицы значения, по <see cref="mode"/>. Значение выставляется через
    /// сам слайдер — границы, wholeNumbers и onValueChanged работают как при перетаскивании
    /// </summary>
    public class SliderStepHandler : MonoBehaviour
    {
        /// <summary>
        /// В чём задан шаг
        /// </summary>
        public enum StepMode
        {
            /// <summary>
            /// Доля диапазона слайдера (0.1 — 10% от minValue..maxValue)
            /// </summary>
            RangeShare,

            /// <summary>
            /// Единицы значения слайдера
            /// </summary>
            Value
        }

        [SerializeField, AutoLink] private Slider slider;

        [SerializeField, Tooltip("В чём задан шаг: доля диапазона слайдера или единицы его значения.")]
        private StepMode mode = StepMode.RangeShare;

        [SerializeField, Min(0f), Tooltip("Шаг за один вызов Up / Down: доля диапазона (0.1 — 10%) или единицы значения.")]
        private float step = 0.1f;

        /// <summary>
        /// Прибавить шаг
        /// </summary>
        public void Up() => Shift(step);

        /// <summary>
        /// Убавить шаг
        /// </summary>
        public void Down() => Shift(-step);

        private void Shift(float delta)
        {
            if (mode == StepMode.RangeShare)
                slider.normalizedValue += delta;
            else
                slider.value += delta;
        }
    }
}
