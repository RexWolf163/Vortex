#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.BuffLogics.Logics
{
    /// <summary>Редакторная часть кровотечения: самопроверка видов и типа урона. Данные не меняет.</summary>
    public sealed partial class Bleeding
    {
        /// <summary>Выбраны наложение и «периодический урон»; тип урона есть в настройках или не определён</summary>
        /// <param name="issues">Замечания — дописывать в конец</param>
        protected override void SelfCheckParameters(List<SelfCheckIssue> issues)
        {
            BuffKindSelfCheck.Check(issues, AnsweredKindsField, AnsweredKinds, CallKinds.Apply,
                ExampleCallKinds.PeriodicDamage);
            issues.AddNested(nameof(damageType), damageType);
        }
    }
}
#endif
