#if UNITY_EDITOR || DEVELOPMENT_BUILD
using Vortex.Unity.NetworkSystem.Drivers.Mock.Abstractions;

namespace Vortex.Unity.NetworkSystem.Drivers.Mock.Bus
{
    /// <summary>
    /// Слот сборки мока: источник подкрутки подключённого мока и две операции над ним — подключить
    /// и отключить. Пустой слот значит, что мок не подключён.
    /// </summary>
    /// <remarks>
    /// Когда подключать и отключать, решает драйвер мока: он снимает себя в начале инициализации,
    /// подключает последним действием успешной инициализации и снимает при уничтожении. Слот ничего
    /// не проверяет и ни о чём не оповещает; при входе в Play без перезагрузки домена не сбрасывается.
    /// </remarks>
    internal static class MockNetworkBus
    {
        /// <summary>Источник подкрутки подключённого мока. <c>null</c> — мок не подключён.</summary>
        internal static IMockTweaksSource Source { get; private set; }

        /// <summary>Подключить источник. Прежний источник, если он был, заменяется.</summary>
        internal static void Connect(IMockTweaksSource source) => Source = source;

        /// <summary>Отключить источник. Слот очищается, только если в нём этот же источник.</summary>
        internal static void Disconnect(IMockTweaksSource source)
        {
            if (ReferenceEquals(Source, source))
                Source = null;
        }
    }
}
#endif
