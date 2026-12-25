#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.Character.Model;
using Vortex.BattleSystem.Examples.Character.Presets;
using Vortex.Core.DatabaseSystem;
using Vortex.Core.DatabaseSystem.Bus;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.Squad.Model
{
    /// <summary>
    /// Общее правило самопроверок отряда: выбранный персонаж есть в базе и годен в герои. Только редактор, данные не
    /// меняет.
    /// </summary>
    internal static class HeroPresetRules
    {
        /// <summary>Проверить ссылку на персонажа-героя</summary>
        /// <param name="issues">Замечания — дописываются в конец</param>
        /// <param name="field">Поле, в котором хранится ссылка</param>
        /// <param name="characterGuid">Guid описания персонажа</param>
        internal static void Check(List<SelfCheckIssue> issues, string field, string characterGuid)
        {
            if (string.IsNullOrEmpty(characterGuid))
                Add(SelfCheckIssueKind.Error, "Персонаж не выбран.");
            else if (Database.GetDriver() is not IDriverEditor database)
                Add(SelfCheckIssueKind.NoContext, "База данных в редакторе недоступна — персонаж не проверен.");
            else if (database.GetPresetForRecord(characterGuid) is not ExampleCharacterPreset preset)
                Add(SelfCheckIssueKind.Error, $"Персонажа с GUID {characterGuid} нет в базе.");
            else if (((ExampleCharacterDefinition)preset.GetData()).GetExtension<HeroStage>() == null)
                Add(SelfCheckIssueKind.Error,
                    $"Персонаж {preset.name} не может быть героем: в пресете нет расширения {nameof(HeroStage)}.");

            void Add(SelfCheckIssueKind kind, string message) => issues.Add(new SelfCheckIssue(field, kind, message));
        }
    }
}
#endif
