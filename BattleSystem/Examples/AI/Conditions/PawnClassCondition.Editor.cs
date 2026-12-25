#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using Vortex.BattleSystem.Examples.Character.Settings;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.AI.Conditions
{
    /// <summary>Редакторная часть условия по классу: пункты списка и самопроверка.</summary>
    public sealed partial class PawnClassCondition
    {
        /// <summary>Пункты списка классов; имя метода задано строкой в атрибуте поля</summary>
        private static IEnumerable<string> ClassOptions() => BattleSystemCharacterSettings.GetClassOptions();

        /// <summary>Список не пуст, классы известны и не повторяются</summary>
        protected override void SelfCheckParameters(List<SelfCheckIssue> issues)
        {
            if (classes.Count == 0)
                issues.Add(new SelfCheckIssue(nameof(classes), SelfCheckIssueKind.Error,
                    "Список классов пуст: условие не выполнится никогда."));
            var known = ClassOptions().ToList();
            AiTypeForm.CheckKeys(issues, nameof(classes), classes, known.Contains, "Класс");
        }
    }
}
#endif
