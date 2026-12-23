using Vortex.Core.SaveSystem.Bus;
using Vortex.Core.SaveSystem.Model;
using Vortex.Sdk.Core.GameCore;

namespace Vortex.Sdk.OnlineShopSystem.Controllers
{
    /// <summary>
    /// Идёт ли игра, в которую можно выдать товар: одно правило для получения и для автоматического хэндлера.
    /// </summary>
    internal static class ReceiveSession
    {
        /// <summary>
        /// Игра идёт или на паузе и сейв не загружается. Участники сохранения загружаются по очереди: до своей очереди игра
        /// ещё числится идущей, а выданное попало бы в уже загруженный инвентарь
        /// </summary>
        internal static bool IsActive => GameController.GetState() is GameStates.Play or GameStates.Paused &&
                                         SaveController.State != SaveControllerStates.Loading;
    }
}
