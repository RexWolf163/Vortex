using Vortex.Core.Extensions.ReactiveValues;
using Vortex.Sdk.Choreography.Abstractions;

namespace Vortex.Sdk.Choreography.Model
{
    /// <summary>
    /// Канал времени хореографа: реактивное время, объявленное в текущей ненулевой точке;
    /// в <c>[Default]</c> и вне прогона — последнее объявленное; <see cref="ChoreographyTime.NotDeclared"/> — не объявлено.
    /// </summary>
    /// <remarks>
    /// Логики нет, не сохраняется. Один на хореографа, живёт вне прогона столько же, сколько хореограф.
    /// Запирается фабрикой контроллера системы до выдачи ссылки; модель ключа не знает.
    /// Очищается входом в ненулевую точку. Дедупликация значения глушит переходы NaN→NaN и x→x —
    /// событие канала не сигнал смены точки. Максимум считать только среди объявленных значений.
    /// </remarks>
    internal sealed class ChoreographyTimeChannel : IChoreographyTimeChannel
    {
        /// <inheritdoc />
        public FloatData Time { get; } = new(ChoreographyTime.NotDeclared);
    }
}
