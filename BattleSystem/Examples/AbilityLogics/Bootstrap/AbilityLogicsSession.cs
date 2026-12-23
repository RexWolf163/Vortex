using UnityEngine;
using Vortex.BattleSystem.Examples.AbilityLogics.Carriers;
using Vortex.BattleSystem.Examples.AbilityLogics.Controllers;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Examples.Battle.Model.Enums;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.BattleSystem.Traits.Bus;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Bootstrap
{
    /// <summary>
    /// Самозапуск пакета на сессию: сброс состояния, регистрация носителя Наблюдателя и подписки на бой, ход и запуски.
    /// Связывает слежение за запусками с предрасчётами — друг о друге они не знают порядка.
    /// </summary>
    /// <remarks>
    /// Порядок на общих событиях — здесь: сначала список запусков, затем предрасчёт. Подписки — после сброса шин
    /// (<c>SubsystemRegistration</c>), до загрузки сцены. Бой отклонил носитель — ошибка в лог, подписок нет: предрасчётов,
    /// счётчиков действий и слежения за запусками в этой сессии не будет.
    /// </remarks>
    internal static class AbilityLogicsSession
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnSessionStart() => ResetState();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            if (!BattleBus.RegisterObserverCarrierProvider(new AbilityLogicsCarrierProvider()))
            {
                AbilityLogicsTools.Error(
                    "Способности не запущены: поставщик носителя Наблюдателя не зарегистрирован.");
                return;
            }

            BattleBus.OnStateChanged -= OnStateChanged;
            BattleBus.OnStateChanged += OnStateChanged;
            BattleBus.OnFact -= OnFact;
            BattleBus.OnFact += OnFact;
            BattleBus.OnExiled -= OnExiled;
            BattleBus.OnExiled += OnExiled;
            BattleBus.OnIdle -= LaunchWatchController.CheckIdle;
            BattleBus.OnIdle += LaunchWatchController.CheckIdle;
            BattleBus.OnTurnStarted -= AbilityForecastController.Plan;
            BattleBus.OnTurnStarted += AbilityForecastController.Plan;
            BattleBus.OnTurnEnded -= AbilityForecastController.Outdate;
            BattleBus.OnTurnEnded += AbilityForecastController.Outdate;
            TraitsBus.OnLaunchCompleted -= OnLaunchCompleted;
            TraitsBus.OnLaunchCompleted += OnLaunchCompleted;
        }

        /// <summary>
        /// Вход в «бой» тоже сбрасывает: волны прошлого боя доигрывают и после выхода из него
        /// </summary>
        private static void OnStateChanged(BattleState previous, BattleState next)
        {
            if (previous == BattleState.Battle || next == BattleState.Battle)
                ResetState();
            if (previous == BattleState.Battle)
                AbilitySlotsController.Reset();
        }

        private static void OnFact(object fact)
        {
            if (fact is not LaunchStepStarted step || BattleBus.Data.State != BattleState.Battle)
                return;
            LaunchWatchController.Add(step);
            AbilityForecastController.Outdate();
        }

        /// <summary>Ушла любая пешка: допустимые цели и заслон стали другими</summary>
        private static void OnExiled(BasePawn pawn)
        {
            AbilityForecastController.Outdate();
            AbilityForecastController.Plan();
        }

        private static void OnLaunchCompleted(AbilityLaunch launch) =>
            BattleEntryController.Run("конец запуска", () =>
            {
                LaunchWatchController.Remove(launch);
                if (!LaunchWatchController.HasRunning)
                    AbilityForecastController.Plan();
            });

        private static void ResetState()
        {
            LaunchWatchController.Reset();
            AbilityForecastController.Reset();
        }
    }
}
