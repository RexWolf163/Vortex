using Vortex.Core.Extensions.ReactiveValues;

namespace Vortex.Core.ImpactWaveSystem.Model.Runtime
{
    /// <summary>
    /// Признак превью: реактивное значение, которое умеет опуститься без оповещения. Наружу отдаётся как
    /// <see cref="BoolData"/>.
    /// </summary>
    /// <remarks>
    /// Обычная запись меняет значение и оповещает одним шагом. При снятии сбоя эти два момента разнесены: значение
    /// опускается вместе со сбросом состояния, подписчики узнают об этом после рассылки о снятии сбоя
    /// (<see cref="ReactiveValue{T}.ForceUpdate"/>).
    /// </remarks>
    internal sealed class PreviewFlag : BoolData
    {
        internal PreviewFlag() : base(false)
        {
        }

        /// <summary>
        /// Опустить без оповещения, в обход ключа владельца. Только для снятия сбоя: оповестить подписчиков обязан
        /// вызывающий.
        /// </summary>
        internal void LowerSilently() => Value = false;
    }
}
