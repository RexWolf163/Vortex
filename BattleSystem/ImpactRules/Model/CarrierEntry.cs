using System.Collections.Generic;
using Vortex.BattleSystem.ImpactRules.Abstractions;
using Vortex.BattleSystem.ImpactRules.Model.Enums;
using Vortex.Core.ImpactWaveSystem.Abstractions;

namespace Vortex.BattleSystem.ImpactRules.Model
{
    /// <summary>
    /// Запись набора носителей пешки по двум осям: членство носителя (призрак / действует / отключён — меняется только
    /// между корнями) и идущий переход (ссылка на корень наложения или снятия, чьё решение читается из журнала его
    /// корневого кадра). Членство хранит только запись (у носителя своего признака нет); ImpactWave его не видит. В наборе
    /// запись определяется самой записью, а не ссылкой на носитель: повторное подключение — новая запись со своим
    /// корнем наложения, поэтому делегат старого корня новую запись не трогает. Пишет только контроллер набора носителей.
    /// </summary>
    public sealed class CarrierEntry
    {
        internal CarrierEntry(ILogicCarrier carrier, CarrierStatus status)
        {
            Carrier = carrier;
            Status = status;
        }

        /// <summary>Носитель</summary>
        public ILogicCarrier Carrier { get; }

        /// <summary>Членство в наборе: призрак / действует / отключён</summary>
        public CarrierStatus Status { get; internal set; }

        /// <summary>
        /// Идущий переход — корень наложения или снятия этой записи, чья капсула уже исполнилась; решение — в журнале его
        /// корневого кадра. Ставит капсула, сбрасывает делегат. Нет — перехода нет или его корень ещё в очереди. Снаружи
        /// переход виден производным состоянием <c>entry.GetDisplayState()</c>
        /// </summary>
        internal RootView TransitionRoot { get; set; }

        /// <summary>
        /// Корень наложения, которым подключён призрак; после выхода из призрака и у заполненного из сохранения — нет
        /// </summary>
        internal RootView ApplyRoot { get; set; }

        /// <summary>
        /// Обёртки реакций носителя для ImpactWave — пока он действует; создаются при входе в «действует», сбрасываются
        /// при выходе. Пишет только контроллер списка реакций пешки
        /// </summary>
        internal List<IImpactReaction> Reactions { get; set; }
    }
}
