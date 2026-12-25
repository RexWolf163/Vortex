#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.AI.Abstractions
{
    /// <summary>Самопроверка условия боя: форма класса, затем поля наследника. Вызывает строка списка ИИ.</summary>
    public abstract partial class BattleCondition : ISelfCheck
    {
        /// <summary>Замечания условия</summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>();
            AiTypeForm.Check(issues, GetType());
            SelfCheckParameters(issues);
            return issues;
        }

        /// <summary>Самопроверка полей наследника; по умолчанию — ничего</summary>
        /// <param name="issues">Замечания — дописывать в конец</param>
        protected virtual void SelfCheckParameters(List<SelfCheckIssue> issues)
        {
        }
    }
}
#endif
