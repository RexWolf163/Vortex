using System.Collections.Generic;
using Vortex.BattleSystem.ImpactRules.Model;

namespace Vortex.BattleSystem.ImpactRules.Abstractions
{
    /// <summary>
    /// Список доступных пешек — шов, который задаёт владелец расчёта (бой; вне боя — владелец Idle-расчёта). Свежий
    /// корень берёт отсюда цели, приёмник фактов и фазу. Основа знает только, доступна ли пешка (есть ли она в списке):
    /// почему пешка недоступна (гибель, укрытие, выход из боя) и что с ней дальше — забота владельца. Недоступная пешка не
    /// исполняет капсулу и реакции даже в корнях, поставленных раньше. Регистрации и защиты владельцем здесь нет — это
    /// контроллер основы.
    /// </summary>
    public interface IPawnRoster
    {
        /// <summary>Доступные пешки: без пустых и повторов (основа проверяет при каждом снимке)</summary>
        IReadOnlyList<BasePawn> Pawns { get; }

        /// <summary>Приёмник фактов; может отсутствовать</summary>
        IFactSink FactSink { get; }

        /// <summary>Фаза — для основы непрозрачна</summary>
        object Phase { get; }
    }
}
