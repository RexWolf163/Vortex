using Vortex.Core.ImpactWaveSystem.Model;
using Vortex.Core.ImpactWaveSystem.Model.Runtime;

namespace Vortex.Core.ImpactWaveSystem.Controllers
{
    /// <summary>Операции волнового счётчика: запись числа, сброс и явное чтение слота превью.</summary>
    public static class ImpactCounterController
    {
        /// <summary>
        /// Записывает число сразу: в области превью — в слот превью, вне её — в само значение. Прибавка —
        /// <c>SetValue(counter.Value + 1)</c>.
        /// </summary>
        /// <param name="counter">Счётчик.</param>
        /// <param name="value">Новое число.</param>
        public static void SetValue(this ImpactCounter counter, int value)
        {
            if (ImpactWaveState.IsPreviewRead)
                counter.Preview = value;
            else
                counter.StoredValue = value;
        }

        /// <summary>
        /// Сбрасывает слот превью до настоящего числа — перед первым корнем превью. Внутри кадра и в сбое отклоняется с
        /// ошибкой в лог. Открытая область превью сбросу не мешает. На паузе идущего корня превью сброс счётчика, который этот
        /// корень уже менял, испортит итог превью — отвечает вызывающий.
        /// </summary>
        /// <param name="counter">Счётчик.</param>
        public static void ResetPreview(this ImpactCounter counter)
        {
            if (ImpactFieldController.CanResetPreview())
                counter.Preview = counter.StoredValue;
        }

        /// <summary>
        /// Слот превью — независимо от области: итог превью после его последнего корня. Число, записанное вне области
        /// после сброса слота, в слот не попадает.
        /// </summary>
        /// <param name="counter">Счётчик.</param>
        public static int GetPreview(this ImpactCounter counter) => counter.Preview;
    }
}
