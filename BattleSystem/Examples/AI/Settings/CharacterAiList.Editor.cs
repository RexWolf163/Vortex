#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.AI.Settings
{
    /// <summary>Самопроверка своего списка ИИ; вызывает пресет персонажа.</summary>
    public sealed partial class CharacterAiList : ISelfCheck
    {
        /// <summary>Замечания списка</summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>();
            issues.AddNested(nameof(list), list);
            return issues;
        }
    }
}
#endif
