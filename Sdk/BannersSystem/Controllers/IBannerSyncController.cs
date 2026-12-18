using Vortex.Core.ResourceSyncSystem.Model;
using Vortex.Sdk.BannersSystem.Presets;

namespace Vortex.Sdk.BannersSystem.Controllers
{
    /// <summary>
    /// Контракт оркестратора синхронизации манифеста баннеров: запуск синхронизации этого запуска приложения и разбор
    /// итогов провайдеров ResourceSync.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Прогресс и завершение синхронизации оркестратор пишет через шину (единственный писатель); состояние
    /// синхронизации между запусками — через контроллер модуля глобального сохранения.</item>
    /// <item>Подписки на итоги ResourceSync и регистрацию источника ссылок делает самозапуск пакета.</item>
    /// <item>Синхронно, главный поток.</item>
    /// </list>
    /// </remarks>
    internal interface IBannerSyncController
    {
        /// <summary>
        /// Запустить синхронизацию при готовности кэша ResourceSync (глобальное сохранение уже прочитано).
        /// Синхронизации нет (пустой ключ записи; ключ записи задан, а ключ провайдера файлов пуст — одна ошибка в лог;
        /// сборка без ResourceSync) — завершить сразу и вернуть <c>false</c>. Не бросает: исключение запуска — ошибка в
        /// лог, завершение ожидания и <c>false</c>.
        /// </summary>
        /// <param name="preset">Пресет пакета.</param>
        /// <returns><c>true</c> — слушать итоги провайдеров (<see cref="HandleResult"/>).</returns>
        bool Start(BannerSetPreset preset);

        /// <summary>
        /// Разобрать один итог запуска провайдера ResourceSync: манифеста или файла баннеров. Пропуск без исключений:
        /// до <see cref="Start"/> и после <c>Start == false</c>; итог манифеста во время цикла докачки; итог файла вне
        /// цикла или не из ожидающих; прочие ключи. Итог манифеста после цикла обрабатывается (новая сверка).
        /// </summary>
        /// <param name="preset">Пресет пакета.</param>
        /// <param name="result">Итог запуска.</param>
        void HandleResult(BannerSetPreset preset, ResourceResult result);
    }
}
