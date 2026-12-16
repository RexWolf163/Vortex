using System;
using Vortex.Unity.UI.StateSwitcher;

namespace Vortex.Sdk.Choreography.TimeLinks
{
    /// <summary>
    /// Болванка связи со временем: этап осознанно объявлен «без своего времени» — время не пишет, соседа нет.
    /// В точке с чтецом считается сеттером: ошибки «чтец без сеттера» не будет, чтец работает со своим числом.
    /// </summary>
    [Serializable]
    public sealed class DummyTimeLink : ChoreographyTimeLink
    {
        /// <inheritdoc />
        protected internal override ChoreographyTimeLinkRole Role => ChoreographyTimeLinkRole.Dummy;

        /// <inheritdoc />
        protected internal override Type NeighborType => null;

        /// <inheritdoc />
        public override void Set()
        {
        }

        /// <inheritdoc />
        public override void DefaultState()
        {
        }

#if UNITY_EDITOR
        /// <inheritdoc />
        public override string DropDownItemName => "Time Link: Dummy";

        /// <inheritdoc />
        public override string DropDownGroupName => "Choreography";

        /// <inheritdoc />
        public override StateItem Clone() => WithOwner(new DummyTimeLink());

        /// <inheritdoc />
        public override bool IsValid() => Owner != null;
#endif
    }
}
