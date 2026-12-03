using UnityEngine;

namespace Vortex.Sdk.EffectSpawnSystem.Handlers
{
    /// <summary>
    /// Трансформ эффекта на цели: пока эффект активен, каждый кадр ставит указанный трансформ в мировую позицию цели
    /// эффекта (<see cref="Components.EffectView.Target"/>). Поведение без цели и при её потере — см.
    /// <see cref="EffectTargetFollowerBase"/>. Выполняется раньше компонентов с порядком по умолчанию
    /// </summary>
    [DefaultExecutionOrder(-1)]
    public sealed class EffectTargetTransformHandler : EffectTargetFollowerBase
    {
        [SerializeField, Tooltip("Трансформ, который ставится в мировую позицию цели эффекта.")]
        private Transform follower;

        protected override Transform Follower => follower;
    }
}
