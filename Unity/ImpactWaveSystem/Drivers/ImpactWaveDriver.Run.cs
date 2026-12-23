using UnityEngine;
using Vortex.Core.ImpactWaveSystem.Bus;

namespace Vortex.Unity.ImpactWaveSystem.Drivers
{
    public sealed partial class ImpactWaveDriver
    {
        /// <summary>
        /// Драйвер, на старт сессии которого подписалось ядро (назначается при подписке на <see cref="OnSessionStart"/>):
        /// его старт сессии сбрасывает ядро при входе в Play без перезагрузки домена. Драйвер вне белого списка
        /// конфигурации драйверов не подписывается и его не меняет.
        /// </summary>
        private static ImpactWaveDriver _connected;

        /// <summary>
        /// Старт сессии: ядро безусловно сбрасывает состояние и снимает готовность. С перезагрузкой домена драйвера ещё
        /// нет и статика ядра свежая — сбрасывать нечего. Порядок методов одной фазы не определён: запускать расчёт из
        /// <c>SubsystemRegistration</c> нельзя.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void StartSession() => _connected?._sessionStart?.Invoke();

        /// <summary>
        /// Подключение драйвера на каждом запуске: снимок лимитов и готовность. Драйвер вне белого списка конфигурации
        /// драйверов не подключается — система выключена.
        /// </summary>
        [RuntimeInitializeOnLoadMethod]
        private static void Run() => ImpactWaveBus.SetDriver(new ImpactWaveDriver());
    }
}
