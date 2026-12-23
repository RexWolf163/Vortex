using Naninovel;
using Vortex.Sdk.Core.GameCore;

namespace Vortex.NaniExtensions.Core
{
    /// <summary>
    /// Запрошенный сейв и сцена: пока сценарий запускается или играет, замок <see cref="GameController.SaveLock"/>
    /// закрыт везде, кроме мест, где допустимо сохранение с позицией (<see cref="SavePositionAllowed"/>). Вне сцены
    /// враппер замок не держит.
    /// </summary>
    public static partial class NaniWrapper
    {
        /// <summary>Держатель замка запрошенного сейва</summary>
        private static readonly object SceneSaveHolder = new();

        /// <summary>
        /// Пересчитать удержание замка. Вызывается на каждой смене того, от чего оно зависит: точки сохранения, шлюз
        /// запуска, старт и останов плеера
        /// </summary>
        private static void RefreshSaveLock()
        {
            var inScene = _isPlaying || _gateOwner != null;
            // Движок уничтожен (выход из плей-мода) — кешированные сервисы протухли, признак не читаем
            if (inScene && !(Engine.Initialized && SavePositionAllowed))
                GameController.SaveLock.Lock(SceneSaveHolder);
            else
                GameController.SaveLock.Unlock(SceneSaveHolder);
        }
    }
}
