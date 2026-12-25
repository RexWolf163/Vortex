using Vortex.BattleSystem.Examples.Battle.Model.Enums;

namespace Vortex.BattleSystem.Examples.BattleUi.View
{
    /// <summary>
    /// Этап боя глазами экрана
    /// </summary>
    internal static class BattleStateExt
    {
        /// <summary>Состав боя собран, и бой есть что показать: идёт или закончен, но ещё не закрыт</summary>
        internal static bool HasField(this BattleState state) =>
            state is BattleState.Battle or BattleState.EndGame or BattleState.Saving;
    }
}
