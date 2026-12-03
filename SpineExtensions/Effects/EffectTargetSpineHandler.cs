using Spine.Unity;
using UnityEngine;
using Vortex.Sdk.EffectSpawnSystem.Components;
using Vortex.Sdk.EffectSpawnSystem.Handlers;

namespace Vortex.SpineExtensions.Effects
{
    /// <summary>
    /// Кость Spine на цели эффекта: пока эффект активен, каждый кадр ставит объект кости в мировую позицию цели
    /// эффекта (<see cref="EffectView.Target"/>, параметр спауна <c>effectTarget</c>). Объект кости —
    /// <see cref="SkeletonUtilityBone"/> в режиме Override с включённой позицией: скелет берёт позицию кости из него.
    /// Поведение без цели и при её потере — см. <see cref="EffectTargetFollowerBase"/>.
    /// Выполняется раньше компонентов Spine: позицию кость получает в том же кадре
    /// </summary>
    [DefaultExecutionOrder(-1)]
    public sealed class EffectTargetSpineHandler : EffectTargetFollowerBase
    {
        [SerializeField,
         Tooltip("Объект кости под внешним управлением: SkeletonUtilityBone в режиме Override с включённой позицией.")]
        private SkeletonUtilityBone bone;

        protected override Transform Follower => bone != null ? bone.transform : null;

        protected override string CheckSetup() =>
            bone.mode != SkeletonUtilityBone.Mode.Override || !bone.position
                ? $"кость «{bone.boneName}» не под внешним управлением: нужен режим Override с включённой позицией"
                : null;
    }
}
