#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.BuffLogics.Logics
{
    /// <summary>Редакторная часть силы из способности: самопроверка вида. Данные не меняет.</summary>
    public sealed partial class AbilityStrength
    {
        /// <summary>Выбрано наложение</summary>
        /// <param name="issues">Замечания — дописывать в конец</param>
        protected override void SelfCheckParameters(List<SelfCheckIssue> issues) =>
            BuffKindSelfCheck.Check(issues, AnsweredKindsField, AnsweredKinds, CallKinds.Apply);
    }
}
#endif
