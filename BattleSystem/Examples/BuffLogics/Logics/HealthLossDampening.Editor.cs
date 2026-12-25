#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.BuffLogics.Logics
{
    /// <summary>Редакторная часть гашения: самопроверка видов и числа. Данные не меняет.</summary>
    public sealed partial class HealthLossDampening
    {
        /// <summary>Видов обращения нет, доля от 1 до 100</summary>
        /// <param name="issues">Замечания — дописывать в конец</param>
        protected override void SelfCheckParameters(List<SelfCheckIssue> issues)
        {
            BuffKindSelfCheck.Check(issues, AnsweredKindsField, AnsweredKinds);
            if (percent < MinPercent || percent > MaxPercent)
                issues.Add(new SelfCheckIssue(nameof(percent), SelfCheckIssueKind.Error,
                    $"Гашение, %: {percent}, а нужно от {MinPercent} до {MaxPercent}."));
        }
    }
}
#endif
