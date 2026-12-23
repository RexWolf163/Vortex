using UnityEngine;
using Vortex.Sdk.Core.GameCore;

namespace Vortex.Sdk.Core.UIHandlers
{
    /// <summary>
    /// Держатель замка запрошенного сейва для вёрстки: пока компонент включён, <see cref="GameController.SaveLock"/>
    /// закрыт и запрошенный сейв ждёт. Вешается на то, посреди чего сохраняться нельзя, — например, на окно боя.
    /// Ручное сохранение не запрещает.
    /// </summary>
    public sealed class SaveLockHandler : MonoBehaviour
    {
        private void OnEnable() => GameController.SaveLock.Lock(this);

        private void OnDisable() => GameController.SaveLock.Unlock(this);
    }
}
