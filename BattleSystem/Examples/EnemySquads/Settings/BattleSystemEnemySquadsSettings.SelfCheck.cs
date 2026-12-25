#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.Battle.Settings;
using Vortex.BattleSystem.Examples.Character.Presets;
using Vortex.BattleSystem.Examples.EnemySquads.Model;
using Vortex.BattleSystem.ImpactRules.Settings;
using Vortex.Core.DatabaseSystem;
using Vortex.Core.DatabaseSystem.Bus;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.EnemySquads.Settings
{
    /// <summary>
    /// Самопроверка настроек отрядов для Data Tests: один ассет в папках <c>Resources</c>, ключи, число участников,
    /// описания персонажей и уровни. Данные не меняет.
    /// </summary>
    public sealed partial class BattleSystemEnemySquadsSettings : ISelfCheck
    {
        /// <summary>Самопроверка настроек отрядов противника</summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>();
            issues.AddResourcesDuplicates(this);

            var battle = SettingsAssetFinder.Find<BattleSystemBattleSettings>(out var problem);
            if (battle == null)
                issues.Add(NoContext($"Предел числа участников не проверен. {problem}"));
            var database = Database.GetDriver() as IDriverEditor;
            if (database == null)
                issues.Add(NoContext("База данных в редакторе недоступна — описания персонажей не проверены."));

            var keys = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < squads.Length; i++)
            {
                var field = $"{nameof(squads)}[{i}]";
                var key = squads[i].Key;
                if (string.IsNullOrEmpty(key))
                    issues.Add(Error(field, "Ключ отряда не задан: вызвать отряд нельзя."));
                else if (!keys.Add(key))
                    issues.Add(Error(field, $"Ключ «{key}» повторяется: вызывается только первый отряд с ним."));

                var count = squads[i].Members.Count;
                if (count == 0)
                    issues.Add(Error(field, $"В отряде «{key}» нет участников: бой с ним не начнётся."));
                else if (battle != null && count > battle.MaxPawnsPerSide)
                    issues.Add(Error(field, $"В отряде «{key}» участников {count}, а бой берёт на сторону не больше " +
                                            $"{battle.MaxPawnsPerSide}: бой с ним не начнётся."));

                for (var j = 0; j < count; j++)
                    AddMemberIssues(issues, $"{field}.members[{j}]", key, squads[i].Members[j], database);
            }

            return issues;
        }

        private static void AddMemberIssues(List<SelfCheckIssue> issues, string field, string key,
            EnemySquadMember member, IDriverEditor database)
        {
            if (string.IsNullOrEmpty(member.CharacterGuid))
                issues.Add(Error(field, $"Отряд «{key}»: персонаж не выбран."));
            else if (database != null &&
                     database.GetPresetForRecord(member.CharacterGuid) is not ExampleCharacterPreset)
                issues.Add(Error(field, $"Отряд «{key}»: персонажа с GUID {member.CharacterGuid} нет в базе."));

            if (member.Level < 1)
                issues.Add(Error(field, $"Отряд «{key}»: уровень {member.Level} меньше 1."));
        }

        private static SelfCheckIssue Error(string field, string message) =>
            new(field, SelfCheckIssueKind.Error, message);

        private static SelfCheckIssue NoContext(string message) =>
            new(nameof(squads), SelfCheckIssueKind.NoContext, message);
    }
}
#endif
