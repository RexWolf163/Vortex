using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Vortex.Core.SaveSystem.Bus;
using Vortex.Core.System.ProcessInfo;
using Vortex.Sdk.BannersSystem.Bus;

namespace Vortex.Sdk.BannersSystem.Bootstrap
{
    /// <summary>
    /// Процесс загрузчика для ожидания синхронизации манифеста баннеров этого запуска. Пакет его не регистрирует:
    /// чтобы загрузка ждала баннеры, проект регистрирует его сам (<c>Loader.Register(new BannersSyncProcess())</c>).
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Прогресс — файлы к загрузке и завершённые (любым итогом).</item>
    /// <item>Ждёт после чтения глобального сохранения: загрузчик выполняет процессы по одному, а синхронизация
    /// начинается только после него.</item>
    /// <item>Ожидание не завершится, если самозапуск ResourceSync не прошёл, провайдер манифеста не запускается при
    /// старте или сеть так и не стала готова; ошибка пресета баннеров — тоже.</item>
    /// </list>
    /// </remarks>
    public sealed class BannersSyncProcess : IProcess
    {
        /// <inheritdoc />
        public ProcessData GetProcessInfo() => BannersBus.SyncProgress;

        /// <inheritdoc />
        public UniTask RunAsync(CancellationToken cancellationToken) => BannersBus.WaitSyncAsync(cancellationToken);

        /// <inheritdoc />
        public Type[] WaitingFor() => new[] { typeof(GlobalSaveController) };
    }
}
