#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEditor;
using UnityEngine;
using Vortex.Sdk.Choreography.Model;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.Sdk.Choreography.Handlers
{
    /// <summary>
    /// Редакторная часть хореографа: кнопки Sync (слои точек — объекты с <see cref="ChoreographyPoint"/> под
    /// хореографом, связка по пути слоя) и «Создать недостающие слои», ключи шины для выпадашек потребителей, показ
    /// прогона в Play Mode (только текущая модель, без накопления).
    /// </summary>
    /// <remarks>
    /// Путь слоя — имена объектов от хореографа до слоя через «/»: прямой дочерний слой — просто имя
    /// (<c>Idle</c>), слой в группе — с именами групп (<c>BaseAttack/StepForward</c>). Группа — любой объект без
    /// <see cref="ChoreographyPoint"/> (например, вложенный префаб набора точек); внутрь слоя поиск не идёт.
    /// </remarks>
    public partial class Choreographer
    {
        /// <summary>Разделитель имён в пути слоя.</summary>
        internal const char LayerPathSeparator = '/';

        /// <summary>Схема хореографа — для редакторных инструментов.</summary>
        internal ChoreographyScheme EditorScheme => scheme;

        /// <summary>Белый список ключей шины — источник выпадашек потребителей.</summary>
        internal IEnumerable<string> GetEventKeys() => eventKeys;

        /// <summary>
        /// Команды цепочек схемы по порядку — источник выпадашек команд у тех, кто их подаёт (хэндлеры других
        /// сборок). Только редактор.
        /// </summary>
        public IEnumerable<string> GetCommands()
        {
            foreach (var chain in scheme.Chains)
                if (chain != null)
                    yield return chain.Command;
        }

        /// <summary>
        /// Все слои под хореографом с путями, в порядке иерархии (повторы путей сохраняются). Внутрь слоя поиск не
        /// идёт: объект с <see cref="ChoreographyPoint"/> внутри слоя слоем не считается.
        /// </summary>
        internal List<(string Path, ChoreographyPoint Layer)> CollectLayers()
        {
            var result = new List<(string, ChoreographyPoint)>();
            CollectLayers(transform, string.Empty, result);
            return result;
        }

        private static void CollectLayers(Transform parent, string prefix,
            List<(string, ChoreographyPoint)> into)
        {
            foreach (Transform child in parent)
            {
                var path = prefix + child.name;
                var layer = child.GetComponent<ChoreographyPoint>();
                if (layer != null)
                    into.Add((path, layer));
                else
                    CollectLayers(child, path + LayerPathSeparator, into);
            }
        }

        /// <summary>Путь объекта от хореографа (имена через «/»); объект не под хореографом — <c>null</c>.</summary>
        internal string LayerPath(Transform target)
        {
            var parts = new List<string>();
            for (var current = target; current != null; current = current.parent)
            {
                if (current == transform)
                    return string.Join(LayerPathSeparator.ToString(), parts);
                parts.Insert(0, current.name);
            }

            return null;
        }

        /// <summary>
        /// Sync: слой точки — объект с <see cref="ChoreographyPoint"/> под хореографом, чей путь совпадает с именем
        /// точки словаря (Ordinal); у начальной точки слоя нет. Найденные слои выключаются (включает их только
        /// хореограф в игре); прямые дочерние слои, не входящие во вложенный префаб, упорядочиваются по словарю
        /// (порядок внутри групп не трогается). Затем самопроверка слоёв — замечания в лог.
        /// </summary>
        [Button("Sync"), DisableInPlayMode]
        private void SyncLayers()
        {
            var points = scheme.Points;
            var byPath = new Dictionary<string, ChoreographyPoint>(StringComparer.Ordinal);
            foreach (var (path, layer) in CollectLayers())
                if (!byPath.ContainsKey(path))
                    byPath.Add(path, layer);

            Undo.RecordObject(this, "Sync choreography layers");
            var found = new ChoreographyPoint[points.Count];
            for (var p = ChoreographyScheme.DefaultPointIndex + 1; p < points.Count; p++)
                if (byPath.TryGetValue(points[p], out var layer))
                    found[p] = layer;
            layers = found;
            EditorUtility.SetDirty(this);

            var order = 0;
            foreach (var layer in layers)
            {
                if (layer == null)
                    continue;
                if (layer.transform.parent == transform && !PrefabUtility.IsPartOfPrefabInstance(layer.gameObject))
                {
                    Undo.RecordObject(layer.transform, "Sync choreography layers");
                    layer.transform.SetSiblingIndex(order++);
                }

                if (layer.gameObject.activeSelf)
                {
                    Undo.RecordObject(layer.gameObject, "Sync choreography layers");
                    layer.gameObject.SetActive(false);
                }
            }

            LogLayerIssues();
        }

        /// <summary>
        /// Связать несвязанные слои: слою под хореографом, чьего пути нет в словаре, добавляется точка с этим путём; слою
        /// вне групп (путь без «/») — ещё и цепочка из одной этой точки с командой по её имени, если такой команды нет
        /// (как у обязательных точек). Цепочки слоёв в группах собирает их владелец (набор скила). Затем Sync.
        /// </summary>
        [Button("Связать несвязанные слои"), DisableInPlayMode]
        private void LinkUnlinkedLayers()
        {
            var serialized = new SerializedObject(this);
            var points = serialized.FindProperty("scheme.points");
            var chains = serialized.FindProperty("scheme.chains");
            var known = new HashSet<string>(scheme.Points, StringComparer.Ordinal);
            var commands = new HashSet<string>(StringComparer.Ordinal);
            foreach (var chain in scheme.Chains)
                if (chain != null)
                    commands.Add(chain.Command);

            foreach (var (path, _) in CollectLayers())
            {
                if (!known.Add(path))
                    continue;

                points.arraySize++;
                var index = points.arraySize - 1;
                points.GetArrayElementAtIndex(index).stringValue = path;
                if (path.IndexOf(LayerPathSeparator) >= 0 || !commands.Add(path))
                    continue;

                chains.arraySize++;
                var created = chains.GetArrayElementAtIndex(chains.arraySize - 1);
                created.FindPropertyRelative("command").stringValue = path;
                var indices = created.FindPropertyRelative("points");
                indices.arraySize = 1;
                indices.GetArrayElementAtIndex(0).intValue = index;
            }

            serialized.ApplyModifiedProperties();
            SyncLayers();
        }

        /// <summary>
        /// Создать слои точкам словаря, у которых их нет: выключенный объект с <see cref="ChoreographyPoint"/> по пути
        /// точки (недостающие группы пути создаются пустыми объектами; группа, оказавшаяся слоем, — предупреждение,
        /// слой не создаётся); затем Sync.
        /// </summary>
        [Button("Создать недостающие слои"), DisableInPlayMode]
        private void CreateMissingLayers()
        {
            var points = scheme.Points;
            var existing = new HashSet<string>(StringComparer.Ordinal);
            foreach (var (path, _) in CollectLayers())
                existing.Add(path);

            for (var p = ChoreographyScheme.DefaultPointIndex + 1; p < points.Count; p++)
            {
                if (string.IsNullOrEmpty(points[p]) || existing.Contains(points[p]))
                    continue;

                var parts = points[p].Split(LayerPathSeparator);
                var parent = transform;
                for (var i = 0; i < parts.Length - 1 && parent != null; i++)
                    parent = EnsureGroup(parent, parts[i], points[p]);
                if (parent == null)
                    continue;

                var layer = new GameObject(parts[parts.Length - 1], typeof(ChoreographyPoint));
                Undo.RegisterCreatedObjectUndo(layer, "Create choreography layer");
                Undo.SetTransformParent(layer.transform, parent, "Create choreography layer");
                layer.transform.localPosition = Vector3.zero;
                layer.SetActive(false);
                existing.Add(points[p]);
            }

            SyncLayers();
        }

        /// <summary>
        /// Группа пути слоя: дочерний объект с этим именем, нет — новый пустой включённый объект. Объект с этим именем
        /// — слой: предупреждение, <c>null</c>.
        /// </summary>
        private Transform EnsureGroup(Transform parent, string groupName, string point)
        {
            var group = parent.Find(groupName);
            if (group != null)
            {
                if (group.GetComponent<ChoreographyPoint>() == null)
                    return group;
                Debug.LogWarning($"[Choreography] «{name}»: точка «{point}» — «{groupName}» в её пути уже слой, " +
                                 "слой не создан.", this);
                return null;
            }

            var created = new GameObject(groupName);
            Undo.RegisterCreatedObjectUndo(created, "Create choreography layer");
            Undo.SetTransformParent(created.transform, parent, "Create choreography layer");
            created.transform.localPosition = Vector3.zero;
            return created.transform;
        }

        /// <summary>Замечания самопроверки слоёв — в лог.</summary>
        private void LogLayerIssues()
        {
            var issues = new List<SelfCheckIssue>();
            CheckLayers(issues);
            foreach (var issue in issues)
            {
                var message = $"[Choreography] «{name}» {issue.Field}: {issue.Message}";
                if (issue.Kind == SelfCheckIssueKind.Error)
                    Debug.LogError(message, this);
                else
                    Debug.LogWarning(message, this);
            }
        }

        [ShowInInspector, HideInEditorMode, ReadOnly, FoldoutGroup("Прогон"), LabelText("Цепочка")]
        private string RunChainDebug => _run.ChainIndex >= 0 ? scheme.Chains[_run.ChainIndex].Command : "—";

        [ShowInInspector, HideInEditorMode, ReadOnly, FoldoutGroup("Прогон"), LabelText("Точка")]
        private string RunPointDebug => _run.ChainIndex >= 0
            ? $"{_run.Step}: {scheme.Points[scheme.Chains[_run.ChainIndex].Points[_run.Step]]}"
            : "—";

        [ShowInInspector, HideInEditorMode, ReadOnly, FoldoutGroup("Прогон"), LabelText("Держат этап")]
        private string RunHoldersDebug
        {
            get
            {
                var names = new List<string>();
                foreach (var holder in _holders)
                    if (holder != null)
                        names.Add($"{holder.name} ({holder.GetType().Name})");
                if (_minTimer != null)
                    names.Add("минимальная длительность");
                return names.Count > 0 ? string.Join(", ", names) : "—";
            }
        }

        [ShowInInspector, HideInEditorMode, ReadOnly, FoldoutGroup("Прогон"), LabelText("Время канала")]
        private float RunTimeDebug => _channel.Time.Value;
    }
}
#endif
