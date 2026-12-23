#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Logics
{
    /// <summary>Редакторная часть маны за убийство: самопроверка видов обращения и доли. Данные не меняет.</summary>
    public sealed partial class ManaOnKill
    {
        /// <summary>Вид обращения — «поддержка», доля от 1 до 100</summary>
        /// <param name="issues">Замечания — дописывать в конец</param>
        protected override void SelfCheckParameters(List<SelfCheckIssue> issues)
        {
            KindSelfCheck.CheckAnswered(issues, this);
            KindSelfCheck.CheckValues(issues, this);
        }
    }
}
#endif
