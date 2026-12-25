using System.Collections.Generic;
using Vortex.BattleSystem.Examples.Pawn.Model;

namespace Vortex.BattleSystem.Examples.Battle.Turns
{
    /// <summary>
    /// Обработчик ходов — очередь ходов, зарегистрированная в шине боя: текущий ход, заявка конца хода и прогноз
    /// следующих ходов. Регистрируется один раз за сессию; шина только передаёт вызовы, правила хода — у реализации.
    /// </summary>
    /// <remarks>
    /// Часть очереди ходов в сборке боя (asmref из пакета TurnFlow). Подменяемость очереди ходов не закладывается: при
    /// смене правил хода часть изымается вместе с ней.
    /// </remarks>
    public interface ITurnFlowHandler : ICurrentTurn
    {
        /// <summary>
        /// Заявка конца хода: проверка и ответ сразу, конец хода — на ближайшем простое ImpactWave и кадре. Отказ — ключ
        /// пуст или от другого хода, ход не в управлении, бой не в «бою», заявка уже принята или поднят признак превью
        /// (ошибка в лог)
        /// </summary>
        /// <param name="key">Ключ хода, который завершают</param>
        /// <returns>Заявка принята</returns>
        bool EndTurn(TurnKey key);

        /// <summary>Прогноз следующих ходов по нынешним отсчётам, параметрам и живым; в бой ничего не пишет</summary>
        /// <param name="count">Сколько ходов, от 0</param>
        /// <returns>Пешки по порядку ходов; бой не в «бою» или ходить некому — пусто</returns>
        IReadOnlyList<ExamplePawn> GetForecast(int count);
    }
}
