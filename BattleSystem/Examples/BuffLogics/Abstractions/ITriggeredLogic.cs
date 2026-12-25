using Vortex.BattleSystem.Examples.BuffLogics.Logics;

namespace Vortex.BattleSystem.Examples.BuffLogics.Abstractions
{
    /// <summary>
    /// Логика баффа, эффект которой срабатывает по событиям: её срабатывания считает <see cref="TriggersDuration"/> над
    /// ней. О самом срабатывании говорит реакция этой логики.
    /// </summary>
    internal interface ITriggeredLogic
    {
        /// <summary>При нынешней настройке срабатывания есть; нет — эффект действует постоянно</summary>
        bool HasTriggers { get; }
    }
}
