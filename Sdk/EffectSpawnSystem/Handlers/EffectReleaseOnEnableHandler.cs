using UnityEngine;
using Vortex.Sdk.EffectSpawnSystem.Components;

namespace Vortex.Sdk.EffectSpawnSystem.Handlers
{
    /// <summary>
    /// Конец эффекта по включению объекта: включение хэндлера возвращает эффект в пул
    /// (<see cref="EffectView.Release"/>) в ближайшем <c>Update</c>. Типичный случай — страховочный слой, который
    /// включает таймер (например, <c>EnableGameDelayForChild</c>), если эффект не завершился штатно.
    ///
    /// Не в самом <c>OnEnable</c>: возврат в пул переносит эффект в другой родитель, а менять иерархию во время
    /// активации объекта Unity запрещает. Выключение хэндлера до <c>Update</c> отменяет завершение
    /// </summary>
    public sealed class EffectReleaseOnEnableHandler : MonoBehaviour
    {
        [SerializeField, Tooltip("Эффект, который завершается. Пусто — подставляется EffectView родителей.")]
        private EffectView effect;

        /// <summary>Хэндлер включён, завершение ждёт ближайшего Update</summary>
        private bool _pending;

        private void OnValidate()
        {
            if (effect == null)
                effect = GetComponentInParent<EffectView>(true);
        }

        private void OnEnable()
        {
            _pending = effect != null;
            if (!_pending)
                Debug.LogError("[EffectReleaseOnEnableHandler] эффект (EffectView) не назначен.", this);
        }

        private void OnDisable() => _pending = false;

        private void Update()
        {
            if (!_pending)
                return;

            _pending = false;
            effect.Release();
        }
    }
}
