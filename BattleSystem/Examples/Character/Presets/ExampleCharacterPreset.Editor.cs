#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.BattleSystem.Examples.Character.Model;
using Vortex.BattleSystem.Examples.Character.Settings;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Core.DatabaseSystem.Bus;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.Character.Presets
{
    /// <summary>
    /// Редакторная часть пресета персонажа: меню создания, список классов и показ замечаний самопроверки под полями.
    /// Данные не меняет.
    /// </summary>
    /// <remarks>
    /// Замечания собираются при открытии инспектора и после изменения пресета. Правку других ассетов — настроек,
    /// способностей — открытый инспектор не замечает до следующего открытия.
    /// </remarks>
    [CreateAssetMenu(fileName = "Character", menuName = "Database/Battle/Character")]
    public sealed partial class ExampleCharacterPreset
    {
        private IReadOnlyList<SelfCheckIssue> _shownIssues;
        private ExampleCharacterDefinition _shownRecord;

        /// <summary>
        /// Рабочая копия для показа. Одна до изменения пресета: копирование глубокое, на каждую отрисовку не годится
        /// </summary>
        private ExampleCharacterDefinition ShownRecord => _shownRecord ??= (ExampleCharacterDefinition)GetData();

        /// <summary>
        /// Пункты списка классов — годные строки настроек; нет ассета настроек — пусто, причину покажет самопроверка.
        /// Потерянный ключ сам не заменяется
        /// </summary>
        /// <remarks>Имя метода задано строкой в атрибуте поля класса</remarks>
        private IEnumerable<string> ClassOptions()
        {
            var settings = BattleSystemCharacterSettings.FindInEditor();
            return settings == null ? Array.Empty<string>() : settings.SelectableClasses;
        }

        /// <summary>Замечания самопроверки под полями пресета</summary>
        [OnInspectorGUI, PropertyOrder(1)]
        private void DrawSelfCheck()
        {
            _shownIssues ??= CharacterIssueBox.Collect(this, () => Check(ShownRecord));
            CharacterIssueBox.Draw(_shownIssues);
        }

        /// <summary>Забыть показанное: при следующей отрисовке собрать заново</summary>
        [OnInspectorInit]
        private void ResetShown()
        {
            _shownRecord = null;
            _shownIssues = null;
        }

        /// <summary>
        /// Данные пресета изменены (инспектор, отмена, загрузка). Только сброс: другие ассеты здесь не читают
        /// </summary>
        private void OnValidate() => ResetShown();

        /// <summary>Описание способности по guid; <c>null</c> — нет, в лог не пишет</summary>
        /// <remarks>
        /// Ищет в базе, загруженной в память: пока её не перечитали, удалённая способность в ней ещё есть, а только что
        /// созданной нет
        /// </remarks>
        private static AbilityDefinition FindAbility(string guid)
        {
            foreach (var ability in Database.GetRecords<AbilityDefinition>())
                if (ability.GuidPreset == guid)
                    return ability;
            return null;
        }
    }
}
#endif
