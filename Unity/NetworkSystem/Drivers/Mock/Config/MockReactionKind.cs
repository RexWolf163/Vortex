#if UNITY_EDITOR || DEVELOPMENT_BUILD
namespace Vortex.Unity.NetworkSystem.Drivers.Mock.Config
{
    /// <summary>
    /// Вид реакции мока на попытку, заданный в настройке: HTTP-ответ, транспортная ошибка или отсутствие
    /// ответа. Исходы, которые порождает сама попытка (нет файла тела, превышен размер ответа), случайный
    /// отказ правила и подкрутка сюда не входят.
    /// </summary>
    internal enum MockReactionKind
    {
        /// <summary>Ответ: попытка завершается HTTP-ответом с кодом, заголовками и телом реакции.</summary>
        Response = 0,

        /// <summary>Транспортная ошибка: попытка завершается ошибкой сети, HTTP-ответа нет.</summary>
        TransportError = 1,

        /// <summary>Не отвечать: попытка не завершается, её прерывает таймаут ядра.</summary>
        NoResponse = 2
    }
}
#endif
