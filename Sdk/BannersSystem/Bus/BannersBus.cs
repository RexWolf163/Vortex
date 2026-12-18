using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Vortex.Core.MaskSystem;
using Vortex.Core.ResourceSyncSystem.Model;
using Vortex.Core.SaveSystem.Bus;
using Vortex.Core.System.ProcessInfo;
using Vortex.Sdk.BannersSystem.Controllers;
using Vortex.Sdk.BannersSystem.Model;
using Vortex.Sdk.BannersSystem.Presets;
using Object = UnityEngine.Object;

namespace Vortex.Sdk.BannersSystem.Bus
{
    /// <summary>
    /// Шина пакета баннеров: событие клика по баннеру; для вьюшек пакета — доступ к основной логике
    /// с получением подтверждённого манифеста; прогресс и ожидание синхронизации манифеста.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Состояние (пресет, контроллеры) пишет только самозапуск пакета. Прогресс и завершение синхронизации
    /// пишет только оркестратор синхронизации.</item>
    /// <item>Готовность данных показа — готовность их владельца: глобальное сохранение прочитано
    /// (<c>GlobalSaveController.IsInit</c>).</item>
    /// <item>Статика сбрасывается при каждом входе в игру (<c>SubsystemRegistration</c>) — и без перезагрузки
    /// домена.</item>
    /// </list>
    /// </remarks>
    public static class BannersBus
    {
        private const string LogTag = "[Banners]";

        /// <summary>
        /// Нажат баннер ротатора или одиночной вьюшки: ключ баннера. Поднимается до перехода по ссылке; клик по
        /// точке выбора не поднимает. Исключение подписчика пишется в лог и не мешает остальным.
        /// </summary>
        public static event Action<string> OnClick;

        /// <summary>Пресет пакета.</summary>
        internal static BannerSetPreset Preset { get; private set; }

        /// <summary>Контроллер основной логики; вьюшки обращаются к нему только через фасады шины.</summary>
        private static IBannerSetController Controller { get; set; }

        /// <summary>Оркестратор синхронизации манифеста; входы — только через фасады шины.</summary>
        private static IBannerSyncController SyncController { get; set; }

        /// <summary>
        /// Прогресс синхронизации этого запуска: <c>Size</c> — файлов к загрузке, <c>Progress</c> — завершено любым
        /// итогом. Поля открыты (форма <see cref="ProcessData"/>), но читателям — только чтение; пишет оркестратор
        /// через <see cref="BeginSyncProgress"/> и <see cref="StepSyncProgress"/>.
        /// </summary>
        internal static ProcessData SyncProgress { get; } = new("Banners");

        private static UniTaskCompletionSource _syncDone = new();

        /// <summary>Поднять событие клика: каждый подписчик изолирован, его исключение — ошибка в лог.</summary>
        internal static void RaiseClick(string key)
        {
            var handlers = OnClick;
            if (handlers == null)
                return;

            foreach (var handler in handlers.GetInvocationList())
            {
                try
                {
                    ((Action<string>)handler).Invoke(key);
                }
                catch (Exception exception)
                {
                    Debug.LogError($"{LogTag} Исключение подписчика OnClick " +
                                   $"{handler.Method.DeclaringType?.Name}.{handler.Method.Name} (ключ «{key}»): {exception}");
                }
            }
        }

        /// <summary>Итоговый набор ротатора с фильтром (<see cref="IBannerSetController.BuildSet"/>).</summary>
        internal static IReadOnlyList<Banner> BuildSet(IReadOnlyList<Mask> white, IReadOnlyList<Mask> black,
            List<Object> owned) =>
            Controller.BuildSet(Preset, ReadEntry(), white, black, owned);

        /// <summary>Баннер одиночной вьюшки (<see cref="IBannerSetController.TryBuildSingle"/>).</summary>
        internal static bool TryBuildSingle(string key, BannerFallbackMode fallback, List<Object> owned,
            out Banner banner) =>
            Controller.TryBuildSingle(Preset, ReadEntry(), key, fallback, owned, out banner);

        /// <summary>Освободить объекты вьюшки (<see cref="IBannerSetController.Release"/>).</summary>
        internal static void Release(List<Object> owned) => Controller.Release(owned);

        /// <summary>Пресет пакета — пишет самозапуск.</summary>
        internal static void Bind(BannerSetPreset preset) => Preset = preset;

        /// <summary>Контроллер основной логики — пишет самозапуск.</summary>
        internal static void BindController(IBannerSetController controller) => Controller = controller;

        /// <summary>Оркестратор синхронизации — пишет самозапуск.</summary>
        internal static void BindSyncController(IBannerSyncController controller) => SyncController = controller;

        /// <summary>Запустить синхронизацию (<see cref="IBannerSyncController.Start"/>).</summary>
        internal static bool StartSync() => SyncController.Start(Preset);

        /// <summary>Итог запуска провайдера ResourceSync (<see cref="IBannerSyncController.HandleResult"/>).</summary>
        internal static void HandleResourceResult(ResourceResult result) => SyncController.HandleResult(Preset, result);

        /// <summary>Начать отсчёт прогресса синхронизации: файлов к загрузке — пишет оркестратор.</summary>
        internal static void BeginSyncProgress(int size)
        {
            SyncProgress.Size = size;
            SyncProgress.Progress = 0;
        }

        /// <summary>Один файл завершён любым итогом — пишет оркестратор.</summary>
        internal static void StepSyncProgress() => SyncProgress.Progress++;

        /// <summary>
        /// Синхронизация этого запуска завершена — пишет оркестратор последним действием шага; повтор безвреден.
        /// </summary>
        internal static void CompleteSync() => _syncDone.TrySetResult();

        /// <summary>
        /// Ожидание «синхронизация этого запуска завершена»: итог манифеста обработан и докачка (если была) закончена,
        /// либо синхронизации нет. После завершения возвращается сразу.
        /// </summary>
        /// <param name="token">Отмена ожидания — <see cref="OperationCanceledException"/> ждущему.</param>
        /// <remarks>Если самозапуск ResourceSync не прошёл (готовность кэша не наступит), ожидание не завершится.</remarks>
        internal static UniTask WaitSyncAsync(CancellationToken token) =>
            _syncDone.Task.AttachExternalCancellation(token);

        // Запись для показа (ТЗ 2.1 п.1, v2): сохранение не прочитано, ключ записи пуст или подтверждённого манифеста
        // нет — null («данных нет»).
        private static string ReadEntry()
        {
            if (!GlobalSaveController.IsInit || string.IsNullOrEmpty(Preset.ResourceKey))
                return null;
            var confirmed = BannersSyncDataController.Data.Confirmed;
            return string.IsNullOrEmpty(confirmed) ? null : confirmed;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            OnClick = null;
            Preset = null;
            Controller = null;
            SyncController = null;
            SyncProgress.Size = 0;
            SyncProgress.Progress = 0;
            _syncDone?.TrySetCanceled();
            _syncDone = new UniTaskCompletionSource();
        }
    }
}
