using UnityEngine;
using Vortex.BattleSystem.Examples.AbilityLogics.Bus;
using Vortex.BattleSystem.Examples.AI.Bus;
using Vortex.BattleSystem.Examples.AI.Controllers;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Examples.Battle.Model.Enums;

namespace Vortex.BattleSystem.Examples.AI.Bootstrap
{
    /// <summary>
    /// Самозапуск пакета на сессию: сброс хода ИИ и замка ожидания, подписки на ход, этап боя и предрасчёты. Подписки —
    /// после сброса шин (<c>SubsystemRegistration</c>), до загрузки сцены.
    /// </summary>
    internal static class AiSession
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnSessionStart()
        {
            AiTurnController.Drop();
            AiBus.Reset();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            BattleBus.OnTurnStarted -= AiTurnController.Start;
            BattleBus.OnTurnStarted += AiTurnController.Start;
            BattleBus.OnTurnEnded -= AiTurnController.Drop;
            BattleBus.OnTurnEnded += AiTurnController.Drop;
            BattleBus.OnStateChanged -= OnStateChanged;
            BattleBus.OnStateChanged += OnStateChanged;
            AbilityLogicsBus.OnForecastsUpdated -= AiTurnController.Continue;
            AbilityLogicsBus.OnForecastsUpdated += AiTurnController.Continue;
        }

        /// <summary>При выходе из «боя» посреди хода событие конца хода не приходит</summary>
        private static void OnStateChanged(BattleState previous, BattleState next)
        {
            if (previous == BattleState.Battle)
                AiTurnController.Drop();
        }
    }
}
