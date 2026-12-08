namespace Vortex.NaniExtensions.Core
{
    /// <summary>
    /// Билет владельца шлюза запуска сценариев (<see cref="NaniWrapper.TryAcquireStartGate"/>): маркер без данных,
    /// сравнивается по ссылке. Каждый захват — новый билет; билет, потерянный на границе сессии, владельцем снова не
    /// становится.
    /// </summary>
    public sealed class NaniStartTicket
    {
        internal NaniStartTicket()
        {
        }
    }
}
