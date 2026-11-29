#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;
using Vortex.Core.NetworkSystem.Bus;

namespace Vortex.Unity.NetworkSystem.Drivers.Mock
{
    internal sealed partial class MockNetworkDriver
    {
        /// <summary>
        /// Регистрация при старте приложения. Ядро принимает драйвер, только если он выбран в DriverConfig;
        /// непринятый экземпляр освобождается — он ничего не занимал.
        /// </summary>
        [RuntimeInitializeOnLoadMethod]
        private static void Run()
        {
            if (!Network.SetDriver(Instance))
                Dispose();
        }
    }
}
#endif
