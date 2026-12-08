using Vortex.Core.Extensions.ReactiveValues;

namespace Vortex.NaniExtensions.Core
{
    /// <summary>
    /// Точки сохранения позиции: набор активных хендлеров вёрстки и признак «сохранение с позицией допустимо».
    /// Набор только в памяти; держатель — хендлер (<c>OnEnable</c>/<c>OnDisable</c>).
    /// </summary>
    public static partial class NaniWrapper
    {
        /// <summary>Активные точки сохранения (держатели)</summary>
        private static readonly MultiLock SavePoints = new();

        /// <summary>Точка сохранения активна (повтор того же держателя ничего не меняет)</summary>
        public static void AddSavePoint(object holder) => SavePoints.Lock(holder);

        /// <summary>Точка сохранения неактивна (держатель, который не добавлялся, ничего не меняет)</summary>
        public static void RemoveSavePoint(object holder) => SavePoints.Unlock(holder);

        /// <summary>
        /// Сохранение с позицией допустимо: есть хотя бы одна активная точка, шлюз запуска свободен и плеер работает
        /// (<see cref="NaniIsPlaying"/>). Шлюз проверяется строже буквы ТЗ: в окне запуска состояние цепочки уже
        /// новое, а играет ещё прежний сценарий — позиция записалась бы под чужим корнем.
        /// </summary>
        public static bool SavePositionAllowed => SavePoints.IsLocked.Value && _gateOwner == null && NaniIsPlaying();
    }
}
