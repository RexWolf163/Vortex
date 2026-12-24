using UnityEngine;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Examples.TurnFlow.Controllers;
using Vortex.Core.ImpactWaveSystem.Bus;
using Vortex.Core.LoggerSystem.Bus;
using Vortex.Core.LoggerSystem.Model;

namespace Vortex.BattleSystem.Examples.TurnFlow.Bootstrap
{
    /// <summary>
    /// Самозапуск очереди ходов на сессию: сброс состояния, затем регистрации в бою (поставщик состояния хода,
    /// поставщик носителя Наблюдателя, обработчик ходов) и подписки на смену этапа боя, изгнание, занятость и признак
    /// превью ImpactWave.
    /// </summary>
    /// <remarks>
    /// Регистрация — после сброса шины боя (<c>SubsystemRegistration</c>), до загрузки сцены. Обработчик ходов
    /// регистрируется последним — его регистрацию не снять. Отказ любой регистрации (бой пишет причину) — ошибка в
    /// лог, дальнейших регистраций и подписок нет: очередь ходов в этой сессии не работает.
    /// </remarks>
    internal static class TurnFlowSession
    {
        private static readonly TurnFlowHandler Handler = new();
        private static readonly TurnStateProvider StateProvider = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnSessionStart() => TurnFlowController.ResetSession();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            if (!BattleBus.RegisterTurnStateProvider(StateProvider))
            {
                NotStarted("поставщик состояния хода не зарегистрирован");
                return;
            }

            if (!BattleBus.RegisterObserverCarrierProvider(TurnFlowController.CarrierProvider))
            {
                NotStarted("поставщик носителя Наблюдателя не зарегистрирован");
                return;
            }

            if (!BattleBus.RegisterTurnFlowHandler(Handler, out var ownerKey))
            {
                NotStarted("обработчик ходов не зарегистрирован");
                return;
            }

            TurnFlowController.SetOwnerKey(ownerKey);
            BattleBus.OnStateChanged -= TurnFlowController.OnStateChanged;
            BattleBus.OnStateChanged += TurnFlowController.OnStateChanged;
            BattleBus.OnExiled -= TurnFlowController.OnExiled;
            BattleBus.OnExiled += TurnFlowController.OnExiled;
            ImpactWaveBus.OnBusyChanged -= TurnFlowController.OnBusyChanged;
            ImpactWaveBus.OnBusyChanged += TurnFlowController.OnBusyChanged;
            ImpactWaveBus.IsPreview.OnUpdateData -= TurnFlowController.OnPreviewChanged;
            ImpactWaveBus.IsPreview.OnUpdateData += TurnFlowController.OnPreviewChanged;
        }

        private static void NotStarted(string reason) =>
            Log.Print(LogLevel.Error, $"Очередь ходов не запущена: {reason}.", "BattleSystem.Examples.TurnFlow");
    }
}
