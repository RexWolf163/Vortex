using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Vortex.BattleSystem.Examples.BattleUi.View.Handlers.Initiative
{
    /// <summary>
    /// Самоудаление карточки ленты инициативы: ставится на слой состояния, который включает свитчер карточки
    /// (например, «Нокаут»). Через <see cref="delay"/> после включения слоя просит карточку удалить себя —
    /// сработает, только если карточка не зафиксирована. Выключение слоя отменяет ожидание
    /// </summary>
    public class InitiativeCardSelfRemoveHandler : MonoBehaviour
    {
        [SerializeField] private FighterInitiativeCard card;

        /// <summary>
        /// Задержка перед удалением — время на анимацию слоя
        /// </summary>
        [SerializeField, Min(0)] private float delay = 0.5f;

        private CancellationTokenSource _cts;

        private void OnEnable()
        {
            if (card == null)
                card = GetComponentInParent<FighterInitiativeCard>(true);
            _cts = new CancellationTokenSource();
            RemoveAfterDelay(_cts.Token).Forget();
        }

        private void OnDisable()
        {
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;
        }

        private async UniTaskVoid RemoveAfterDelay(CancellationToken token)
        {
            if (await UniTask.Delay((int)(delay * 1000), cancellationToken: token).SuppressCancellationThrow())
                return;
            card.TryRemoveSelf();
        }
    }
}
