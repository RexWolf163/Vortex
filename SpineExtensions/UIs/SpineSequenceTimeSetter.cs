using System;
using UnityEngine;
using Vortex.Sdk.Choreography.TimeLinks;
using Vortex.Unity.UI.StateSwitcher;

namespace Vortex.SpineExtensions.UIs
{
    /// <summary>
    /// Сеттер времени хореографии для Spine: в <c>Set</c> объявляет время точки — длительность цепочки соседнего
    /// <see cref="SpineAnimationSequenceSwitch"/> по данным скелета (время шага или длина его анимации).
    /// </summary>
    /// <remarks>
    /// С ветками — время той ветки, что сосед выбрал (или выберет) при этом включении состояния; ставить сеттер в списке
    /// до или после соседа — равнозначно. Играть нечего (ветка без шагов, условия не выполнены) — время 0.
    /// Данные скелета не готовы (нет скелета, состояния анимации или анимации шага) — время не объявляется,
    /// ошибка в лог. <c>TimeScale</c> не учитывается. Вне Play Mode <c>Set</c> ничего не делает.
    /// </remarks>
    [Serializable]
    public sealed class SpineSequenceTimeSetter : ChoreographyTimeLink
    {
        private const string LogTag = "[SpineSequenceTimeSetter]";

        /// <inheritdoc />
        protected override ChoreographyTimeLinkRole Role => ChoreographyTimeLinkRole.Setter;

        /// <inheritdoc />
        protected override Type NeighborType => typeof(SpineAnimationSequenceSwitch);

        /// <inheritdoc />
        public override void Set()
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
                return;
#endif
            if (FindNeighbor() is not SpineAnimationSequenceSwitch neighbor)
                return;

            var seconds = neighbor.GetSequenceDuration();
            if (float.IsNaN(seconds))
            {
                Debug.LogError($"{LogTag} данные скелета соседней цепочки Spine не готовы — время точки не объявлено.",
                    Owner);
                return;
            }

            DeclareTime(seconds);
        }

        /// <inheritdoc />
        public override void DefaultState()
        {
        }

#if UNITY_EDITOR
        /// <inheritdoc />
        public override string DropDownItemName => "Time Link: Spine Sequence Setter";

        /// <inheritdoc />
        public override string DropDownGroupName => "Choreography";

        /// <inheritdoc />
        public override StateItem Clone() => WithOwner(new SpineSequenceTimeSetter());

        /// <inheritdoc />
        public override bool IsValid() => Owner != null;
#endif
    }
}
