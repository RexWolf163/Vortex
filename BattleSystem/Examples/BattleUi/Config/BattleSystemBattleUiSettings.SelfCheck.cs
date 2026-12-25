#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.BattleUi.Config
{
    /// <summary>
    /// Самопроверка настроек показа боя для Data Tests: один ассет в папках <c>Resources</c>, префаб поля и label
    /// заданы. Данные не меняет.
    /// </summary>
    public sealed partial class BattleSystemBattleUiSettings : ISelfCheck
    {
        /// <summary>Самопроверка настроек показа боя</summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>();
            issues.AddResourcesDuplicates(this);
            if (view == null)
                issues.Add(new SelfCheckIssue(nameof(view), SelfCheckIssueKind.Error,
                    "Префаб поля боя не задан: окно боя откроется пустым."));
            if (string.IsNullOrEmpty(pawnPrefabLabel))
                issues.Add(new SelfCheckIssue(nameof(pawnPrefabLabel), SelfCheckIssueKind.Error,
                    "Label списков «персонаж → префаб пешки» не задан: бой не начнётся."));
            return issues;
        }
    }
}
#endif
