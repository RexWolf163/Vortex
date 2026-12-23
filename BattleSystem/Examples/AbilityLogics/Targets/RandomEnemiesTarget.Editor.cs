#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.AbilityLogics.Logics;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Targets
{
    /// <summary>Редакторная часть вида «случайные враги»: самопроверка числа целей. Данные не меняет.</summary>
    public sealed partial class RandomEnemiesTarget
    {
        /// <summary>Число целей не меньше 1 — то же правило, что у состава способности</summary>
        /// <param name="issues">Замечания — дописывать в конец</param>
        protected override void SelfCheckParameters(List<SelfCheckIssue> issues) =>
            KindSelfCheck.CheckValues(issues, this);
    }
}
#endif
