using UnityEngine;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Examples.BuffLogics.Carriers;
using Vortex.BattleSystem.Examples.BuffLogics.Controllers;
using Vortex.Core.LoggerSystem.Bus;
using Vortex.Core.LoggerSystem.Model;

namespace Vortex.BattleSystem.Examples.BuffLogics.Bootstrap
{
    /// <summary>
    /// Самозапуск пакета на сессию: сброс пересчёта характеристик, регистрация носителя службы баффов в бою и подписка
    /// пересчёта на этапы боя.
    /// </summary>
    /// <remarks>
    /// Регистрация — после сброса шины боя (<c>SubsystemRegistration</c>), до загрузки сцены. Поставщик на каждую сессию
    /// новый. Отказ — ошибка в лог, подписки нет: в этой сессии баффы погибших не гаснут, баффы характеристик ничего не
    /// меняют, остальные работают.
    /// </remarks>
    internal static class BuffLogicsSession
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnSessionStart() => CharacteristicRecalcController.ResetSession();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            var provider = new BuffLogicsCarrierProvider();
            if (!BattleBus.RegisterObserverCarrierProvider(provider))
            {
                Log.Print(LogLevel.Error,
                    "Служба баффов не запущена: поставщик носителя Наблюдателя не зарегистрирован. Баффы погибших не " +
                    "гаснут, характеристики не пересчитываются.", "BattleSystem.Examples.BuffLogics");
                return;
            }

            CharacteristicRecalcController.SetCarrierProvider(provider);
            BattleBus.OnStateChanged -= CharacteristicRecalcController.OnStateChanged;
            BattleBus.OnStateChanged += CharacteristicRecalcController.OnStateChanged;
        }
    }
}
