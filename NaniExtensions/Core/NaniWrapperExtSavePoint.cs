using Vortex.Core.Extensions.ReactiveValues;

namespace Vortex.NaniExtensions.Core
{
    /// <summary>
    /// Точки сохранения позиции: наборы активных хендлеров вёрстки — простые (разрешают) и инверсные (запрещают) — и
    /// признак «сохранение с позицией допустимо». Наборы только в памяти; держатель — хендлер
    /// (<c>OnEnable</c>/<c>OnDisable</c>).
    /// </summary>
    public static partial class NaniWrapper
    {
        /// <summary>Активные простые точки сохранения (держатели)</summary>
        private static readonly MultiLock SavePoints = new();

        /// <summary>Активные инверсные точки сохранения (держатели): хотя бы одна — сохранение с позицией запрещено</summary>
        private static readonly MultiLock InvertedSavePoints = new();

        /// <summary>
        /// Точка сохранения активна: простая (<paramref name="inverted"/> = <c>false</c>) разрешает сохранение с
        /// позицией, инверсная — запрещает. Повтор того же держателя ничего не меняет
        /// </summary>
        public static void AddSavePoint(object holder, bool inverted = false)
        {
            if (inverted)
                InvertedSavePoints.Lock(holder);
            else
                SavePoints.Lock(holder);
            RefreshSaveLock();
        }

        /// <summary>
        /// Точка сохранения неактивна — снимается из обоих наборов (держатель, который не добавлялся, ничего не меняет)
        /// </summary>
        public static void RemoveSavePoint(object holder)
        {
            SavePoints.Unlock(holder);
            InvertedSavePoints.Unlock(holder);
            RefreshSaveLock();
        }

        /// <summary>
        /// Сохранение с позицией допустимо: есть хотя бы одна активная простая точка и ни одной инверсной, шлюз запуска
        /// свободен и плеер работает (<see cref="NaniIsPlaying"/>). Шлюз проверяется строже буквы ТЗ: в окне запуска
        /// состояние цепочки уже новое, а играет ещё прежний сценарий — позиция записалась бы под чужим корнем.
        /// </summary>
        public static bool SavePositionAllowed => SavePoints.IsLocked.Value && !InvertedSavePoints.IsLocked.Value &&
                                                  _gateOwner == null && NaniIsPlaying();
    }
}
