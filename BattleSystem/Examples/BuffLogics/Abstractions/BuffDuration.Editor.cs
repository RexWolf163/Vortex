#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.BuffLogics.Logics;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.BuffLogics.Abstractions
{
    /// <summary>Редакторная часть срока баффа: самопроверка видов и числа. Данные не меняет.</summary>
    public abstract partial class BuffDuration
    {
        /// <summary>Выбраны наложение и «остаток баффа», срок не меньше 1</summary>
        /// <param name="issues">Замечания — дописывать в конец</param>
        protected sealed override void SelfCheckParameters(List<SelfCheckIssue> issues)
        {
            BuffKindSelfCheck.Check(issues, AnsweredKindsField, AnsweredKinds, CallKinds.Apply,
                ExampleCallKinds.BuffRemaining);
            if (count < 1)
                issues.Add(new SelfCheckIssue(nameof(count), SelfCheckIssueKind.Error,
                    $"Срок {count} меньше 1 — наложение баффа закончится исключением."));
        }
    }
}
#endif
