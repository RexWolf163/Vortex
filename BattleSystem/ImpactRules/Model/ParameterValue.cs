using Vortex.Core.Extensions.ReactiveValues;

namespace Vortex.BattleSystem.ImpactRules.Model
{
    /// <summary>
    /// Реактивное значение параметра ×100 для показа: последнее опубликованное число и событие его смены. Пишет только
    /// основа; <c>Set</c> снаружи отклоняется с ошибкой в лог
    /// </summary>
    public sealed class ParameterValue : ReactiveValue<long>
    {
        private readonly object _key = new();

        internal ParameterValue(long value)
        {
            Value = value;
            SetOwner(_key);
        }

        /// <summary>Опубликовать значение; прежнее — ничего, другое — событие подписчикам</summary>
        internal void Publish(long value) => Set(value, _key);
    }
}
