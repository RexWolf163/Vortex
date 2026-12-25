using Cysharp.Threading.Tasks;

namespace Vortex.BattleSystem.Examples.BattleUi.Models
{
    /// <summary>
    /// Заказ боя: с кем, где и чем закончилось. Живёт от запуска до закрытия боя, «начать заново» его не завершает.
    /// Составы сторон не хранит — каждый старт собирает их заново. Пишет только контроллер запуска
    /// </summary>
    internal sealed class BattleOrder
    {
        /// <param name="enemySquad">Ключ отряда противника</param>
        /// <param name="battlefield">Ключ поля боя</param>
        internal BattleOrder(string enemySquad, string battlefield)
        {
            EnemySquad = enemySquad;
            Battlefield = battlefield;
        }

        /// <summary>Ключ отряда противника</summary>
        internal string EnemySquad { get; }

        /// <summary>Ключ поля боя</summary>
        internal string Battlefield { get; }

        /// <summary>Исход; до выхода из окна итогов — <see cref="BattleOutcome.None"/></summary>
        internal BattleOutcome Outcome { get; set; } = BattleOutcome.None;

        /// <summary>Завершается, когда бой закрыт; бой погас вместе с игрой — отменяется</summary>
        internal UniTaskCompletionSource Closed { get; } = new();
    }
}
