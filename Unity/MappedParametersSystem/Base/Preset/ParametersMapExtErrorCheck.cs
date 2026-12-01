using System;
using System.Collections.Generic;
using System.Linq;
using Sirenix.OdinInspector;
using Sirenix.Utilities;
using UnityEngine;
#if UNITY_EDITOR
using Vortex.Unity.DataTestsSystem.SelfCheck;
#endif

namespace Vortex.Unity.MappedParametersSystem.Base.Preset
{
    public partial class ParametersMapStorage
#if UNITY_EDITOR
        : ISelfCheck
#endif
    {
#if UNITY_EDITOR

        /// <summary>
        /// Самопроверка для Data Tests — только чтение. Правила те же, что у проверки инспектора
        /// (<see cref="CheckErrors"/>), но та при ошибке исправляет данные (переименовывает, сбрасывает родителя),
        /// поэтому здесь они сформулированы отдельно: пустые и неуникальные названия, пустой элемент, пустой или
        /// несуществующий родитель, цикл родителей.
        /// </summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>();
            var names = new HashSet<string>();

            var bases = baseParams ?? new string[0];
            for (var i = 0; i < bases.Length; i++)
            {
                var field = $"{nameof(baseParams)}[{i}]";
                if (bases[i].IsNullOrWhitespace())
                    issues.Add(new SelfCheckIssue(field, SelfCheckIssueKind.Error, "Пустое название базового параметра"));
                else if (!names.Add(bases[i]))
                    issues.Add(new SelfCheckIssue(field, SelfCheckIssueKind.Error,
                        $"Неуникальное название параметра «{bases[i]}»"));
            }

            var mapped = mappedParams ?? new MappedParameterPreset[0];
            var byName = new Dictionary<string, MappedParameterPreset>();
            for (var i = 0; i < mapped.Length; i++)
            {
                var field = $"{nameof(mappedParams)}[{i}]";
                var param = mapped[i];
                if (param == null)
                    issues.Add(new SelfCheckIssue(field, SelfCheckIssueKind.Error, "Пустой элемент производных параметров"));
                else if (param.Name.IsNullOrWhitespace())
                    issues.Add(new SelfCheckIssue(field, SelfCheckIssueKind.Error, "Пустое название производного параметра"));
                else if (!names.Add(param.Name))
                    issues.Add(new SelfCheckIssue(field, SelfCheckIssueKind.Error,
                        $"Неуникальное название параметра «{param.Name}»"));
                else
                    byName.Add(param.Name, param);
            }

            for (var i = 0; i < mapped.Length; i++)
            {
                var param = mapped[i];
                if (param == null)
                    continue;

                var links = param.parents ?? new MappedParameterLink[0];
                for (var j = 0; j < links.Length; j++)
                {
                    var field = $"{nameof(mappedParams)}[{i}].parents[{j}]";
                    var link = links[j];
                    if (link == null || link.Parent.IsNullOrWhitespace())
                        issues.Add(new SelfCheckIssue(field, SelfCheckIssueKind.Error,
                            $"У параметра «{param.Name}» не задан родитель"));
                    else if (!names.Contains(link.Parent))
                        issues.Add(new SelfCheckIssue(field, SelfCheckIssueKind.Error,
                            $"Несуществующий родитель «{link.Parent}» у параметра «{param.Name}»"));
                }

                if (!param.Name.IsNullOrWhitespace() && HasParentCycle(param, byName))
                    issues.Add(new SelfCheckIssue($"{nameof(mappedParams)}[{i}]", SelfCheckIssueKind.Error,
                        $"Цикличный указатель родителей у параметра «{param.Name}»"));
            }

            return issues;
        }

        // Достижим ли сам параметр по цепочке родителей
        private static bool HasParentCycle(MappedParameterPreset start, Dictionary<string, MappedParameterPreset> byName)
        {
            var visited = new HashSet<string>();
            var pending = new Stack<string>();
            PushParents(start, pending);
            while (pending.Count > 0)
            {
                var name = pending.Pop();
                if (name == start.Name)
                    return true;
                if (visited.Add(name) && byName.TryGetValue(name, out var preset))
                    PushParents(preset, pending);
            }

            return false;
        }

        private static void PushParents(MappedParameterPreset preset, Stack<string> pending)
        {
            foreach (var link in preset.parents ?? new MappedParameterLink[0])
                if (link != null && !link.Parent.IsNullOrWhitespace())
                    pending.Push(link.Parent);
        }

        private bool validated = false;

        private bool Error { get; set; }

        [OnInspectorInit]
        private void OnValidate()
        {
            if (validated)
                return;
            validated = true;

            baseParams ??= new String[0];
            mappedParams ??= new MappedParameterPreset[0];

            foreach (var param in mappedParams)
            {
                if (param == null)
                    continue;

                param.EditorInit(this);
            }
        }

        private void OnListChanged()
        {
            validated = false;
            CheckErrors();
        }

        /// <summary>
        /// Проверка на ошибки 
        /// </summary>
        private void CheckErrors()
        {
            var list = new List<string>();
            var temp = baseParams;
            for (var i = 0; i < temp.Length; i++)
            {
                var n = temp[i];
                if (n.IsNullOrWhitespace())
                    continue;
                if (list.Contains(n))
                {
                    baseParams[i] = AddNumber(baseParams[i]);
                    list.Clear();
                    Debug.LogError($"\u2757 Неуникальное название параметра «{n}»", this);
                    CheckErrors();
                    return;
                }

                list.Add(n);
            }

            for (var i = 0; i < mappedParams.Length; i++)
            {
                var mappedParam = mappedParams[i];
                if (mappedParam == null)
                {
                    Debug.LogError($"\u2757 Null значение в конфиге", this);
                    continue;
                }

                var n = mappedParam.Name;
                if (n.IsNullOrWhitespace())
                    continue;
                if (list.Contains(n))
                {
                    mappedParams[i].name = AddNumber(mappedParams[i].name);
                    list.Clear();
                    Debug.LogError($"\u2757 Неуникальное название параметра «{n}»", this);
                    CheckErrors();
                    return;
                }

                list.Add(n);
            }

            foreach (var mappedParam in mappedParams)
            {
                if (mappedParam == null)
                    continue;

                var ar = mappedParam.Parents.Where(s => !list.Contains(s.Parent)).ToArray();
                foreach (var parameterLink in ar)
                {
                    if (parameterLink is MappedParameterLink p)
                        p.parent = "";
                    Debug.LogError($"\u2757 Несуществующий родитель у параметра {mappedParam.Name}", this);
                }
            }

            //проверка на цикл
            list.Clear();
            foreach (var mappedParam in mappedParams)
                SearchTop(mappedParam, list);

            Error = baseParams.Contains(string.Empty)
                    || mappedParams.Any(p => p != null
                                             && (p.Name.IsNullOrWhitespace()
                                                 || p.Parents.Any(l => l is { Parent: "" })));
        }

        /// <summary>
        /// Ищет верхнеуровневых родителей
        /// </summary>
        /// <param name="preset"></param>
        /// <param name="road"></param>
        /// <returns></returns>
        private List<string> SearchTop(MappedParameterPreset preset, List<string> road)
        {
            var result = new List<string>();
            if (preset == null)
                return result;
            var levelRoad = new List<string>();
            levelRoad.AddRange(road);
            levelRoad.Add(preset.Name);
            foreach (var parent in preset.Parents)
            {
                if (road.Contains(parent.Parent))
                {
                    if (parent is MappedParameterLink p)
                        p.parent = "";
                    Debug.LogError($"\u2757 Обнаружен цикличный указатель родителей для параметра «{preset.Name}»", this);
                    continue;
                }

                if (parent.Parent.IsNullOrWhitespace())
                {
                    result.Add(null);
                    continue;
                }

                if (baseParams.Contains(parent.Parent))
                {
                    result.Add(parent.Parent);
                    continue;
                }

                var target = mappedParams.FirstOrDefault(p => p != null && p.Name == parent.Parent);
                result.AddRange(SearchTop(target, levelRoad));
            }

            return result;
        }

        /// <summary>
        /// Увеличивает текстовый номер на 1
        /// </summary>
        /// <param name="name"></param>
        /// <returns></returns>
        private string AddNumber(string name)
        {
            var ar = name.Split('_').ToList();
            var i = 0;
            if (ar.Count == 2)
                if (!Int32.TryParse(ar[^1], out i))
                    return name + $"_1";
            ar.RemoveAt(ar.Count - 1);
            return string.Join('_', ar) + $"_{++i}";
        }
#endif
    }
}