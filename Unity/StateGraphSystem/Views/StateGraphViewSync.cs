#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Sirenix.OdinInspector;
using UnityEditor;
using Vortex.Core.DatabaseSystem;
using Vortex.Core.DatabaseSystem.Bus;
using Vortex.Unity.StateGraphSystem.Presets;
using Vortex.Unity.UI.StateSwitcher;

namespace Vortex.Unity.StateGraphSystem.Views
{
    /// <summary>
    /// Сверка состояний свитчера с узлами графа: списки недостающих и лишних состояний
    /// и кнопка Sync, которая добавляет недостающие (пустыми, в конец) и удаляет лишние
    /// </summary>
    public partial class StateGraphView
    {
        /// <summary>GUID записи графа (для подсветки в визуализаторе)</summary>
        internal string EditorGraphGuid => graph;

        [ShowInInspector, ReadOnly, ShowIf("@GetMissingStates().Count > 0"), PropertyOrder(20), HideInPlayMode]
        [ListDrawerSettings(IsReadOnly = true), LabelText("Missing states")]
        private List<string> MissingStates => GetMissingStates();

        [ShowInInspector, ReadOnly, ShowIf("@GetExtraStates().Count > 0"), PropertyOrder(21), HideInPlayMode]
        [ListDrawerSettings(IsReadOnly = true), LabelText("Extra states")]
        private List<string> ExtraStates => GetExtraStates();

        [Button("Sync switcher states"), PropertyOrder(22), HideInPlayMode]
        [ShowIf("@GetMissingStates().Count > 0 || GetExtraStates().Count > 0")]
        private void Sync()
        {
            var names = GetNodeNames();
            if (names == null || switcher == null)
                return;

            var states = switcher.States.Where(state => names.Contains(state.Name)).ToList();
            foreach (var name in names)
                if (states.All(state => state.Name != name))
                    states.Add(CreateState(name));

            Undo.RecordObject(switcher, "Sync StateGraph states");
            typeof(UIStateSwitcher).GetField("states", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(switcher, states.ToArray());
            EditorUtility.SetDirty(switcher);
            PrefabUtility.RecordPrefabInstancePropertyModifications(switcher);
        }

        // Списки, а не массивы: ToArray() на пустой выборке отдаёт общий Array.Empty,
        // и Odin рисует второй список как «Reference to MissingStates». ToList() всегда создаёт новый экземпляр
        private List<string> GetMissingStates()
        {
            var names = GetNodeNames();
            if (names == null || switcher == null)
                return new List<string>();
            return names.Where(name => switcher.GetState(name) < 0).ToList();
        }

        private List<string> GetExtraStates()
        {
            var names = GetNodeNames();
            if (names == null || switcher == null)
                return new List<string>();
            return switcher.States.Select(state => state.Name).Where(name => !names.Contains(name)).ToList();
        }

        /// <summary>Имена узлов графа в порядке узлов (без пустых и повторов); null — пресет не найден</summary>
        private List<string> GetNodeNames()
        {
            if (string.IsNullOrEmpty(graph))
                return null;
            if ((Database.GetDriver() as IDriverEditor)?.GetPresetForRecord(graph) is not StateGraphPreset preset)
                return null;

            var names = new List<string>();
            foreach (var node in preset.RawNodes)
                if (node != null && !string.IsNullOrEmpty(node.Name) && !names.Contains(node.Name))
                    names.Add(node.Name);
            return names;
        }

        private static UIStateSwitcher.StateData CreateState(string name)
        {
            var state = new UIStateSwitcher.StateData();
            typeof(UIStateSwitcher.StateData).GetField("name", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(state, name);
            return state;
        }
    }
}
#endif