#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Traits.Settings
{
    /// <summary>Самопроверка настроек пакета черт: предел шагов запуска не меньше 0</summary>
    public sealed partial class BattleSystemTraitsSettings : ISelfCheck
    {
        /// <inheritdoc />
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>();
            issues.AddResourcesDuplicates(this);
            if (!IsValidMaxLaunchSteps(maxLaunchSteps))
                issues.Add(new SelfCheckIssue(nameof(maxLaunchSteps), SelfCheckIssueKind.Error,
                    $"Предел шагов запуска {maxLaunchSteps} меньше 0 — контроллер настроек пакета откажет."));
            return issues;
        }
    }
}
#endif
