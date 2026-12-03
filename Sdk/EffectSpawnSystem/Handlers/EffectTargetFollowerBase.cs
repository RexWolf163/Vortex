using UnityEngine;
using Vortex.Sdk.EffectSpawnSystem.Components;

namespace Vortex.Sdk.EffectSpawnSystem.Handlers
{
    /// <summary>
    /// Основа хэндлеров «объект эффекта на цели»: пока эффект активен, каждый кадр ставит объект-последователь
    /// (<see cref="Follower"/>) в мировую позицию цели эффекта (<see cref="EffectView.Target"/>, параметр спауна
    /// <c>effectTarget</c>).
    ///
    /// Цель задана — последователь следует за ней. Цели нет — последователь возвращается в исходную локальную позицию
    /// префаба (эффект из пула не наследует цель прошлого цикла). Цель уничтожена во время эффекта — последователь
    /// остаётся в последней позиции. Ошибка настройки — лог при включении эффекта, последователь в этом цикле
    /// не трогается
    /// </summary>
    public abstract class EffectTargetFollowerBase : MonoBehaviour
    {
        [SerializeField, Tooltip("Эффект, чья цель задаёт позицию. Пусто — подставляется EffectView родителей.")]
        private EffectView effect;

        /// <summary>Исходная локальная позиция последователя в префабе</summary>
        private Vector3 _homePosition;

        /// <summary>Настройка годна в текущем цикле эффекта</summary>
        private bool _valid;

        /// <summary>Объект, который ставится на цель; <c>null</c> — не назначен</summary>
        protected abstract Transform Follower { get; }

        /// <summary>
        /// Дополнительная проверка настройки наследника (последователь уже назначен); <c>null</c> — годна, иначе причина
        /// </summary>
        protected virtual string CheckSetup() => null;

        protected virtual void OnValidate()
        {
            if (effect == null)
                effect = GetComponentInParent<EffectView>(true);
        }

        protected virtual void Awake()
        {
            var follower = Follower;
            if (follower != null)
                _homePosition = follower.localPosition;
        }

        protected virtual void OnEnable()
        {
            _valid = Validate();
            if (!_valid)
                return;

            var target = effect.Target;
            if (target != null)
                Follower.position = target.position;
            else
                Follower.localPosition = _homePosition;
        }

        protected virtual void Update()
        {
            if (!_valid)
                return;

            var target = effect.Target;
            if (target != null)
                Follower.position = target.position;
        }

        /// <summary>Проверка настройки; ошибка — в лог</summary>
        private bool Validate()
        {
            string reason;
            if (effect == null)
                reason = "эффект (EffectView) не назначен";
            else if (Follower == null)
                reason = "объект, который ставится на цель, не назначен";
            else
                reason = CheckSetup();

            if (reason == null)
                return true;

            Debug.LogError($"[{GetType().Name}] {reason}.", this);
            return false;
        }
    }
}
