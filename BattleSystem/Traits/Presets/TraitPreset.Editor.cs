#if UNITY_EDITOR
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEditor;
using Vortex.Core.DatabaseSystem.Model.Enums;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Traits.Presets
{
    /// <summary>
    /// Редакторная часть пресета черты: самопроверка (одиночная запись, состав по правилам пресета, перенос в рабочую
    /// копию) и её показ под полями (кэш до изменения данных). Наследник отдаёт свои слот-списки с ролью, обязательные
    /// слоты стратегий и сверку переноса своих свойств. Данные не меняет — запись не одиночная только отмечается.
    /// </summary>
    /// <remarks>
    /// Понимаемые типы логик с типами пешек не сверяются: черта накладывается на любую пешку основы. Что понимаемый
    /// тип — пешка основы, проверяет самопроверка логики; несовпадение типа с пешкой отвергает основа при исполнении.
    /// </remarks>
    public abstract partial class TraitPreset<T> : ISelfCheck
    {
        private IReadOnlyList<SelfCheckIssue> _shownIssues;

        /// <summary>Самопроверка пресета черты</summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>();
            if (type != RecordTypes.Singleton)
                issues.Add(new SelfCheckIssue(nameof(type), SelfCheckIssueKind.Error,
                    "Черта — только одиночная запись (Singleton)."));

            var lists = new List<RoledSlotList>
            {
                new(nameof(behaviour), behaviour, TraitSlotRole.Behaviour),
                new(nameof(reactions), reactions, TraitSlotRole.Reactions)
            };
            CollectSlotLists(lists);
            var strategies = new List<StrategySlot>();
            CollectStrategies(strategies);
            TraitPresetRules.CheckComposition(issues, nameof(fieldDeclarations), fieldDeclarations, lists, strategies);

            var record = (T)GetData();
            TraitPresetRules.CheckListTransfer(issues, nameof(behaviour), behaviour, record.Behaviour);
            TraitPresetRules.CheckListTransfer(issues, nameof(reactions), reactions, record.Reactions);
            TraitPresetRules.CheckDeclarationsTransfer(issues, nameof(fieldDeclarations), fieldDeclarations,
                record.FieldDeclarations);
            CheckRecordTransfer(issues, record);
            return issues;
        }

        /// <summary>Слот-списки наследника с ролью; по умолчанию — нет</summary>
        /// <param name="lists">Списки пресета — дописывать в конец</param>
        private protected virtual void CollectSlotLists(List<RoledSlotList> lists)
        {
        }

        /// <summary>Обязательные слоты стратегий наследника; по умолчанию — нет</summary>
        /// <param name="strategies">Слоты пресета — дописывать в конец</param>
        private protected virtual void CollectStrategies(List<StrategySlot> strategies)
        {
        }

        /// <summary>Сверка переноса свойств наследника; по умолчанию — ничего</summary>
        /// <param name="issues">Замечания — дописывать в конец</param>
        /// <param name="record">Рабочая копия после переноса</param>
        private protected virtual void CheckRecordTransfer(List<SelfCheckIssue> issues, T record)
        {
        }

        /// <summary>Замечания самопроверки под полями пресета; самопроверка — один раз до изменения данных</summary>
        [OnInspectorGUI, PropertyOrder(1)]
        private void DrawSelfCheck()
        {
            _shownIssues ??= SelfCheck();
            foreach (var issue in _shownIssues)
                EditorGUILayout.HelpBox($"{issue.Field}: {issue.Message}", issue.Kind switch
                {
                    SelfCheckIssueKind.Error => MessageType.Error,
                    SelfCheckIssueKind.Warning => MessageType.Warning,
                    _ => MessageType.Info
                });
        }

        /// <summary>Данные пресета изменены (инспектор, отмена, загрузка) — сбросить кэш показа самопроверки</summary>
        protected virtual void OnValidate() => _shownIssues = null;
    }
}
#endif
