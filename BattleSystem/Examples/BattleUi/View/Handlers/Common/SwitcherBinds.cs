using System.Collections.Generic;
using UnityEngine;
using Vortex.Unity.UI.StateSwitcher;
#if UNITY_EDITOR
using UnityEditor;
using Vortex.Core.DatabaseSystem;
using Vortex.Core.DatabaseSystem.Bus;
using Vortex.Unity.DatabaseSystem.Presets;
using Vortex.Unity.DataTestsSystem.SelfCheck;
#endif

namespace Vortex.BattleSystem.Examples.BattleUi.View.Handlers.Common
{
    /// <summary>
    /// Привязка «GUID записи БД → состояние свитчера» (<see cref="SwitcherBinds"/>)
    /// </summary>
    public interface ISwitcherBind
    {
        /// <summary>
        /// GUID записи
        /// </summary>
        string Id { get; }

        /// <summary>
        /// Состояние свитчера; -1 — не задано
        /// </summary>
        int State { get; }

#if UNITY_EDITOR
        void SetState(int value);
#endif
    }

    /// <summary>
    /// Общее для хэндлеров, переключающих свитчер по GUID записи БД (<see cref="Fighters.FighterIdSwitchHandler"/>):
    /// поиск состояния привязки, а в редакторе — выбор состояний, проверка повторов и синхронизация состояний свитчера
    /// с привязками
    /// </summary>
    public static class SwitcherBinds
    {
        /// <summary>
        /// Состояние привязки записи; привязки нет или у неё не задано состояние — -1
        /// </summary>
        public static int StateOf(IReadOnlyList<ISwitcherBind> binds, string guid)
        {
            if (string.IsNullOrEmpty(guid))
                return -1;
            foreach (var bind in binds)
                if (bind != null && bind.Id == guid && bind.State >= 0)
                    return bind.State;
            return -1;
        }

#if UNITY_EDITOR
        /// <summary>
        /// Состояния свитчера для выбора: имя → номер. Повтор имени — в выбор попадает первое состояние
        /// </summary>
        public static Dictionary<string, int> GetStates(UIStateSwitcher switcher)
        {
            var result = new Dictionary<string, int>();
            if (switcher == null)
                return result;
            var states = switcher.States;
            for (var i = 0; i < states.Length; i++)
                result.TryAdd(states[i].Name ?? "", i);
            return result;
        }

        /// <summary>
        /// Сообщение о привязках с одинаковой записью; повторов нет — <c>null</c>
        /// </summary>
        public static string DuplicatesError(IReadOnlyList<ISwitcherBind> binds)
        {
            var first = new Dictionary<string, int>();
            var repeats = new List<string>();
            for (var i = 0; i < binds.Count; i++)
            {
                var id = binds[i]?.Id;
                if (string.IsNullOrEmpty(id))
                    continue;
                if (first.TryGetValue(id, out var index))
                    repeats.Add($"#{index} и #{i}");
                else
                    first.Add(id, i);
            }

            return repeats.Count == 0
                ? null
                : $"Одинаковые пресеты в привязках: {string.Join(", ", repeats)}";
        }

        /// <summary>
        /// Самопроверка для Data Tests — то же правило, что <see cref="DuplicatesError"/>: замечание на каждую
        /// повторную привязку. В игре срабатывает первая привязка записи
        /// </summary>
        /// <param name="binds">Привязки</param>
        /// <param name="field">Имя поля привязок у владельца</param>
        public static List<SelfCheckIssue> DuplicateIssues(IReadOnlyList<ISwitcherBind> binds, string field)
        {
            var issues = new List<SelfCheckIssue>();
            var first = new Dictionary<string, int>();
            for (var i = 0; i < binds.Count; i++)
            {
                var id = binds[i]?.Id;
                if (string.IsNullOrEmpty(id))
                    continue;
                if (first.TryGetValue(id, out var index))
                    issues.Add(new SelfCheckIssue($"{field}[{i}]", SelfCheckIssueKind.Error,
                        $"Тот же пресет, что в привязке #{index}: срабатывает первая привязка."));
                else
                    first.Add(id, i);
            }

            return issues;
        }

        /// <summary>
        /// Подгонка состояний свитчера под привязки по имени: состояние совпадает с привязкой, если называется как
        /// её пресет. Совпадающие состояния и <paramref name="defaultState"/> не меняются; остальные удаляются; пресетам
        /// без состояния создаётся новое с именем пресета (по настройке «Дублировать» свитчера — с копией элементов
        /// последнего состояния). Привязки переставляются на состояние своего пресета; номера
        /// <paramref name="defaultState"/> и стартового состояния свитчера пересчитываются
        /// </summary>
        public static void Sync(Object owner, UIStateSwitcher switcher, IReadOnlyList<ISwitcherBind> binds,
            ref int defaultState, string undoName)
        {
            // Имена пресетов — до изменений: битый GUID падает, ничего не испортив
            var names = new string[binds.Count];
            var driver = (IDriverEditor)Database.GetDriver();
            for (var i = 0; i < binds.Count; i++)
                if (!string.IsNullOrEmpty(binds[i].Id))
                    names[i] = ((IRecordPreset)driver.GetPresetForRecord(binds[i].Id)).Name;
            var wanted = new HashSet<string>();
            foreach (var name in names)
                if (name != null)
                    wanted.Add(name);

            Undo.RecordObject(owner, undoName);
            Undo.RecordObject(switcher, undoName);

            var so = new SerializedObject(switcher);
            var states = so.FindProperty("states");
            var startState = so.FindProperty("stateOnEnable");
            var count = states.arraySize;

            // Остаются default и первое состояние с именем пресета из привязок; остальные удаляются
            var keep = new bool[count];
            var kept = new HashSet<string>();
            for (var i = 0; i < count; i++)
            {
                var name = StateName(states, i);
                keep[i] = i == defaultState || (wanted.Contains(name) && kept.Add(name));
            }

            var remap = new int[count];
            var next = 0;
            for (var i = 0; i < count; i++)
                remap[i] = keep[i] ? next++ : -1;
            for (var i = count - 1; i >= 0; i--)
                if (!keep[i])
                    states.DeleteArrayElementAtIndex(i);

            if (defaultState >= 0 && defaultState < count)
                defaultState = remap[defaultState];
            var start = startState.intValue;
            startState.intValue = start >= 0 && start < count && remap[start] >= 0
                ? remap[start]
                : Mathf.Max(defaultState, 0);

            // Состояния по имени после удаления; недостающие — создаются в конце
            var byName = new Dictionary<string, int>();
            for (var i = 0; i < states.arraySize; i++)
                byName.TryAdd(StateName(states, i), i);

            var duplicate = so.FindProperty("duplicateOnCreate").boolValue;
            for (var i = 0; i < binds.Count; i++)
            {
                if (names[i] == null)
                {
                    var old = binds[i].State;
                    binds[i].SetState(old >= 0 && old < count ? remap[old] : -1);
                    continue;
                }

                if (!byName.TryGetValue(names[i], out var index))
                {
                    index = states.arraySize;
                    states.InsertArrayElementAtIndex(index);
                    var state = states.GetArrayElementAtIndex(index);
                    state.FindPropertyRelative("name").stringValue = names[i];
                    var items = state.FindPropertyRelative("stateItems");
                    if (index == 0 || !duplicate)
                        items.arraySize = 0;
                    else
                        DetachSharedItems(items);
                    byName.Add(names[i], index);
                }

                binds[i].SetState(index);
            }

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(switcher);
            EditorUtility.SetDirty(owner);
        }

        private static string StateName(SerializedProperty states, int index) =>
            states.GetArrayElementAtIndex(index).FindPropertyRelative("name").stringValue;

        /// <summary>
        /// Вставка в конец массива копирует последнее состояние вместе со ссылками SerializeReference —
        /// элементы нового состояния заменяются независимыми копиями
        /// </summary>
        private static void DetachSharedItems(SerializedProperty items)
        {
            for (var i = 0; i < items.arraySize; i++)
            {
                var item = items.GetArrayElementAtIndex(i);
                if (item.managedReferenceValue is StateItem original)
                    item.managedReferenceValue = original.Clone();
            }
        }
#endif
    }
}
