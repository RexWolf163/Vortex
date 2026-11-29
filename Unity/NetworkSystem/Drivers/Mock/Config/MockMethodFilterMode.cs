#if UNITY_EDITOR || DEVELOPMENT_BUILD
namespace Vortex.Unity.NetworkSystem.Drivers.Mock.Config
{
    /// <summary>
    /// Режим отбора попыток правилом мока по HTTP-методу: любой метод или ровно один.
    /// Сам метод задаётся отдельным полем правила.
    /// </summary>
    internal enum MockMethodFilterMode
    {
        /// <summary>Любой метод: правило метод не проверяет.</summary>
        Any = 0,

        /// <summary>Ровно заданный: правило ловит только попытки с методом из своего поля.</summary>
        Exact = 1
    }
}
#endif
