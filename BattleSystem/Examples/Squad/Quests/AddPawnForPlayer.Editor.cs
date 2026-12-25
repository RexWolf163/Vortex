#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.Squad.Model;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.Squad.Quests
{
    /// <summary>
    /// Редакторная часть выдачи: подпись в списке логик квеста и самопроверка выбранного персонажа. Данные не меняет.
    /// </summary>
    public sealed partial class AddPawnForPlayer : ISelfCheck
    {
        /// <summary>Самопроверка: персонаж выбран, есть в базе и годен в герои</summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>();
            HeroPresetRules.Check(issues, nameof(characterGuid), characterGuid);
            return issues;
        }

        /// <summary>Подпись логики</summary>
        protected override string GetEditorLabel() => "Add pawn for player";
    }
}
#endif
