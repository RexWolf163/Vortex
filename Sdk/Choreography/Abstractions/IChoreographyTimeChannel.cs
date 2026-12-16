using Vortex.Core.Extensions.ReactiveValues;
using Vortex.Sdk.Choreography.Model;

namespace Vortex.Sdk.Choreography.Abstractions
{
    /// <summary>
    /// Канал времени на чтение: время, объявленное в текущей ненулевой точке,
    /// в <c>[Default]</c> — последнее объявленное; <see cref="ChoreographyTime.NotDeclared"/> — не объявлено.
    /// Запись — операция хореографа, не этого контракта.
    /// </summary>
    public interface IChoreographyTimeChannel
    {
        /// <summary>
        /// Время точки, секунды. Заперто ключом владельца системы хореографа:
        /// <c>Set</c> извне отклоняется с ошибкой. Подписчик получает оповещение и при очистке —
        /// значение проверять через <see cref="ChoreographyTime.IsDeclared"/>. Исключение подписчика хореограф пишет
        /// в лог и продолжает вход в точку; подписчики после бросившего это оповещение не получают.
        /// </summary>
        FloatData Time { get; }
    }
}
