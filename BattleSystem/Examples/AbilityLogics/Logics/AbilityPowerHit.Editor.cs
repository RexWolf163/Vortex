#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Logics
{
    /// <summary>Редакторная часть удара от силы способностей: самопроверка. Данные не меняет.</summary>
    public sealed partial class AbilityPowerHit
    {
        /// <summary>Тип урона есть в настройках «Математика боя»</summary>
        /// <param name="issues">Замечания — дописывать в конец</param>
        protected override void SelfCheckHit(List<SelfCheckIssue> issues)
        {
            if (damageType != null)
                issues.AddNested(nameof(damageType), damageType);
        }
    }
}
#endif
