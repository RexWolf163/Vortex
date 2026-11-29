using UnityEngine;
using Vortex.Core.NetworkSystem.Bus;

namespace Vortex.Unity.NetworkSystem.Drivers.Uwr
{
    public sealed partial class UwrNetworkDriver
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
