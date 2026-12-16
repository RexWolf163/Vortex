#if UNITY_EDITOR
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEditor;
using UnityEngine;
using Vortex.Sdk.Choreography.Model;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.Sdk.Choreography.Handlers
{
    /// <summary>
    /// Редакторная часть хореографа: кнопка Sync (оси из дочерних объектов и проверка их свитчеров против словаря),
    /// ключи шины для выпадашек потребителей, показ прогона в Play Mode (только текущая модель, без накопления).
    /// </summary>
    public partial class Choreographer
    {
        /// <summary>Схема — для кнопки «Настроить свитчер» оси.</summary>
        internal ChoreographyScheme EditorScheme => scheme;

        /// <summary>Белый список ключей шины — источник выпадашек потребителей.</summary>
        internal IEnumerable<string> GetEventKeys() => eventKeys;

        /// <summary>
        /// Sync: оси — компоненты <see cref="ChoreographyAxis"/> в дочерних объектах, чей ближайший хореограф — этот;
        /// затем проверка осей (свитчер, состояния против словаря, клапаны и связи) — замечания в лог.
        /// </summary>
        [Button("Sync"), DisableInPlayMode]
        private void SyncAxes()
        {
            var found = new List<ChoreographyAxis>();
            foreach (var axis in GetComponentsInChildren<ChoreographyAxis>(true))
                if (axis.GetComponentInParent<Choreographer>(true) == this)
                    found.Add(axis);

            Undo.RecordObject(this, "Sync choreography axes");
            axes = found.ToArray();
            EditorUtility.SetDirty(this);

            var issues = new List<SelfCheckIssue>();
            CheckAxes(issues);
            foreach (var issue in issues)
                Debug.LogError($"[Choreography] «{name}» {issue.Field}: {issue.Message}", this);
        }

        [ShowInInspector, HideInEditorMode, ReadOnly, FoldoutGroup("Прогон"), LabelText("Цепочка")]
        private string RunChainDebug => _run.ChainIndex >= 0 ? scheme.Chains[_run.ChainIndex].Command : "—";

        [ShowInInspector, HideInEditorMode, ReadOnly, FoldoutGroup("Прогон"), LabelText("Точка")]
        private string RunPointDebug => _run.ChainIndex >= 0
            ? $"{_run.Step}: {scheme.Points[scheme.Chains[_run.ChainIndex].Points[_run.Step]]}"
            : "—";

        [ShowInInspector, HideInEditorMode, ReadOnly, FoldoutGroup("Прогон"), LabelText("Время канала")]
        private float RunTimeDebug => _channel.Time.Value;
    }
}
#endif
