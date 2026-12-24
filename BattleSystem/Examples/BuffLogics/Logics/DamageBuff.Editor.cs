#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.BuffLogics.Logics
{
    /// <summary>Редакторная часть баффа урона: самопроверка типа урона. Данные не меняет.</summary>
    public sealed partial class DamageBuff
    {
        /// <summary>Тип урона есть в настройках «Математика боя» или не определён</summary>
        /// <param name="issues">Замечания — дописывать в конец</param>
        private protected override void SelfCheckModifier(List<SelfCheckIssue> issues) =>
            issues.AddNested(nameof(damageType), damageType);
    }
}
#endif
