#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.BattleUi.Config
{
    /// <summary>
    /// Самопроверка настроек показа боя для Data Tests: один ассет в папках <c>Resources</c>, префаб поля и списки
    /// пешек заданы. Данные не меняет.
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
            if (pawnBinders.Length == 0)
                issues.Add(new SelfCheckIssue(nameof(pawnBinders), SelfCheckIssueKind.Error,
                    "Списки «персонаж → префаб пешки» не заданы: бой не начнётся."));
            for (var i = 0; i < pawnBinders.Length; i++)
                if (pawnBinders[i] == null)
                    issues.Add(new SelfCheckIssue($"{nameof(pawnBinders)}[{i}]", SelfCheckIssueKind.Error,
                        "Список «персонаж → префаб пешки» не выбран: бой не начнётся."));
            return issues;
        }
    }
}
#endif
