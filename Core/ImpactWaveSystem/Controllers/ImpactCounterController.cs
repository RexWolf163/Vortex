using Vortex.Core.ImpactWaveSystem.Model;
using Vortex.Core.ImpactWaveSystem.Model.Runtime;

namespace Vortex.Core.ImpactWaveSystem.Controllers
{
    /// <summary>Операция волнового счётчика: запись числа.</summary>
    public static class ImpactCounterController
    {
        /// <summary>
        /// Записывает число сразу: под признаком превью — в слот превью, без него — в настоящее число. Прибавка —
        /// <c>SetValue(counter.Value + 1)</c>.
        /// </summary>
        /// <param name="counter">Счётчик.</param>
        /// <param name="value">Новое число.</param>
        public static void SetValue(this ImpactCounter counter, int value)
        {
            if (ImpactWaveState.IsPreview)
                counter.WritePreview(value);
            else
                counter.RealValue = value;
        }
    }
}
