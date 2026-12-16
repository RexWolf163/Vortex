#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Vortex.Sdk.Choreography.Conditions;
using Vortex.Sdk.Choreography.Items;
using Vortex.Sdk.Choreography.Model;
using Vortex.Sdk.Choreography.TimeLinks;
using Vortex.Unity.DataTestsSystem.SelfCheck;
using Vortex.Unity.UI.StateSwitcher;

namespace Vortex.Sdk.Choreography.Handlers
{
    /// <summary>
    /// Самопроверка хореографа (только чтение): схема (вложенно), слот политики, оси и их свитчеры против словаря
    /// (Inv-1, Inv-8), клапаны и связи со временем в состояниях (Inv-3, Inv-9, Д-6), время точек (чтец без сеттера,
    /// два сеттера), белый список ключей и потребители шины в иерархии (Inv-5).
    /// </summary>
    /// <remarks>
    /// Потребители проверяются только в иерархии хореографа и только с прямой ссылкой на него: потребитель через
    /// сторонний <c>IDataStorage</c> и потребители вне префаба не видны (ограничение Б7-6).
    /// </remarks>
    public partial class Choreographer
    {
        /// <inheritdoc />
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>();
            issues.AddNested(nameof(scheme), scheme);

            if (commandPolicy == null)
                issues.Add(new SelfCheckIssue(nameof(commandPolicy), SelfCheckIssueKind.Error,
                    "политика команд не задана."));

            CheckAxes(issues);
            CheckEventKeys(issues);
            CheckConsumers(issues);
            return issues;
        }

        /// <summary>
        /// Оси: заданы, у каждой свитчер; состояния = словарь по порядку и именам; <c>[Default]</c> пуст;
        /// в остальных состояниях — ровно один клапан и ровно одна связь этой оси; время точек.
        /// </summary>
        private void CheckAxes(List<SelfCheckIssue> issues)
        {
            var points = scheme.Points;
            var readers = new bool[points.Count];
            var dummies = new bool[points.Count];
            var setters = new int[points.Count];
            var seen = new HashSet<ChoreographyAxis>();

            for (var i = 0; i < axes.Length; i++)
            {
                var path = $"{nameof(axes)}[{i}]";
                var axis = axes[i];
                if (axis == null)
                {
                    issues.Add(new SelfCheckIssue(path, SelfCheckIssueKind.Error, "ось не задана."));
                    continue;
                }

                if (!seen.Add(axis))
                {
                    issues.Add(new SelfCheckIssue(path, SelfCheckIssueKind.Error,
                        $"ось «{axis.name}» повторяется в списке — этапы её точек засчитывались бы сразу."));
                    continue;
                }

                var switcher = axis.Switcher;
                if (switcher == null)
                {
                    issues.Add(new SelfCheckIssue(path, SelfCheckIssueKind.Error, $"у оси «{axis.name}» нет свитчера."));
                    continue;
                }

                var states = switcher.States;
                if (states.Length != points.Count)
                    issues.Add(new SelfCheckIssue(path, SelfCheckIssueKind.Error,
                        $"ось «{axis.name}»: состояний {states.Length}, точек в словаре {points.Count}."));

                var count = Math.Min(states.Length, points.Count);
                for (var p = 0; p < count; p++)
                    if (!string.Equals(states[p].Name, points[p], StringComparison.Ordinal))
                        issues.Add(new SelfCheckIssue(path, SelfCheckIssueKind.Error,
                            $"ось «{axis.name}»: состояние {p} «{states[p].Name}», точка словаря «{points[p]}»."));

                if (states.Length > ChoreographyScheme.DefaultPointIndex
                    && states[ChoreographyScheme.DefaultPointIndex].StateItems.Length > 0)
                    issues.Add(new SelfCheckIssue(path, SelfCheckIssueKind.Error,
                        $"ось «{axis.name}»: состояние {ChoreographyScheme.DefaultPointName} не пустое."));

                for (var p = ChoreographyScheme.DefaultPointIndex + 1; p < count; p++)
                    CheckAxisState(issues, path, axis, states[p], p, readers, dummies, setters);
            }

            for (var p = ChoreographyScheme.DefaultPointIndex + 1; p < points.Count; p++)
            {
                if (readers[p] && setters[p] == 0 && !dummies[p])
                    issues.Add(new SelfCheckIssue(nameof(axes), SelfCheckIssueKind.Error,
                        $"точка «{points[p]}»: есть чтец времени, нет сеттера и болванки."));
                if (setters[p] > 1)
                    issues.Add(new SelfCheckIssue(nameof(axes), SelfCheckIssueKind.Warning,
                        $"точка «{points[p]}»: сеттеров времени {setters[p]} — в канале будет максимум."));
            }
        }

        /// <summary>
        /// Состояние ненулевой точки: ровно один клапан и ровно одна связь, хозяин — эта ось; связь согласована
        /// (болванка ⇔ нет типа соседа) и её сосед найден однозначно. Роли связи копятся по точкам.
        /// </summary>
        private static void CheckAxisState(List<SelfCheckIssue> issues, string path, ChoreographyAxis axis,
            UIStateSwitcher.StateData state, int point, bool[] readers, bool[] dummies, int[] setters)
        {
            var where = $"ось «{axis.name}», состояние «{state.Name}»";
            var valves = 0;
            var links = 0;
            foreach (var item in state.StateItems)
            {
                if (item is StageValve valve)
                {
                    valves++;
                    if (valve.Owner != axis)
                        issues.Add(new SelfCheckIssue(path, SelfCheckIssueKind.Error, $"{where}: хозяин клапана — не эта ось."));
                }

                if (item is not ChoreographyTimeLink link)
                    continue;

                links++;
                if (link.Owner != axis)
                    issues.Add(new SelfCheckIssue(path, SelfCheckIssueKind.Error, $"{where}: хозяин связи — не эта ось."));

                var isDummy = link.Role == ChoreographyTimeLinkRole.Dummy;
                if (isDummy != (link.NeighborType == null))
                {
                    issues.Add(new SelfCheckIssue(path, SelfCheckIssueKind.Error,
                        $"{where}: связь {link.GetType().Name} — роль {link.Role} не согласована с типом соседа " +
                        "(тип соседа пуст только у болванки)."));
                    continue;
                }

                switch (link.Role)
                {
                    case ChoreographyTimeLinkRole.Reader:
                        readers[point] = true;
                        break;
                    case ChoreographyTimeLinkRole.Setter:
                        setters[point]++;
                        break;
                    case ChoreographyTimeLinkRole.Dummy:
                        dummies[point] = true;
                        break;
                }

                if (isDummy)
                    continue;

                var neighbors = 0;
                foreach (var other in state.StateItems)
                    if (!ReferenceEquals(other, link) && link.NeighborType.IsInstanceOfType(other))
                        neighbors++;
                if (neighbors != 1)
                    issues.Add(new SelfCheckIssue(path, SelfCheckIssueKind.Error,
                        $"{where}: соседей связи типа {link.NeighborType.Name} — {neighbors}, нужен ровно один."));
            }

            if (valves != 1)
                issues.Add(new SelfCheckIssue(path, SelfCheckIssueKind.Error, $"{where}: клапанов {valves}, нужен ровно один."));
            if (links != 1)
                issues.Add(new SelfCheckIssue(path, SelfCheckIssueKind.Error,
                    $"{where}: связей со временем {links}, нужна ровно одна."));
        }

        /// <summary>
        /// Потребители шины в иерархии хореографа с прямой ссылкой на него (хэндлеры — компоненты; listener'ы
        /// и условия — в <c>[SerializeReference]</c> любых компонентов): ключ из белого списка; у каждого ключа
        /// списка есть потребитель.
        /// </summary>
        private void CheckConsumers(List<SelfCheckIssue> issues)
        {
            var usedKeys = new HashSet<string>(StringComparer.Ordinal);
            foreach (var behaviour in GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (behaviour == null)
                    continue;

                if (behaviour is ChoreographyEventHandler handler)
                    CheckConsumer(issues, usedKeys, handler.EditorChoreographer, handler.EditorKey,
                        $"хэндлер на «{handler.name}»");

                using var serialized = new SerializedObject(behaviour);
                var property = serialized.GetIterator();
                while (property.Next(true))
                {
                    if (property.propertyType != SerializedPropertyType.ManagedReference)
                        continue;
                    switch (property.managedReferenceValue)
                    {
                        case ChoreographyEventListener listener:
                            CheckConsumer(issues, usedKeys, listener.EditorChoreographer, listener.EditorKey,
                                $"listener на «{behaviour.name}» ({property.propertyPath})");
                            break;
                        case ChoreographyEventCondition condition:
                            CheckConsumer(issues, usedKeys, condition.EditorChoreographer, condition.EditorKey,
                                $"условие на «{behaviour.name}» ({property.propertyPath})");
                            break;
                    }
                }
            }

            for (var i = 0; i < eventKeys.Length; i++)
                if (!string.IsNullOrWhiteSpace(eventKeys[i]) && !usedKeys.Contains(eventKeys[i]))
                    issues.Add(new SelfCheckIssue($"{nameof(eventKeys)}[{i}]", SelfCheckIssueKind.Error,
                        $"у ключа «{eventKeys[i]}» нет потребителя в иерархии хореографа."));
        }

        /// <summary>Потребитель этого хореографа: ключ учтён и должен быть в белом списке.</summary>
        private void CheckConsumer(List<SelfCheckIssue> issues, HashSet<string> usedKeys, Choreographer target,
            string key, string where)
        {
            if (target != this)
                return;

            usedKeys.Add(key ?? string.Empty);
            if (string.IsNullOrEmpty(key) || Array.IndexOf(eventKeys, key) < 0)
                issues.Add(new SelfCheckIssue(nameof(eventKeys), SelfCheckIssueKind.Error,
                    $"{where}: ключ «{key}» вне белого списка."));
        }

        /// <summary>Ключи белого списка — непустые и уникальные (Ordinal).</summary>
        private void CheckEventKeys(List<SelfCheckIssue> issues)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < eventKeys.Length; i++)
            {
                var path = $"{nameof(eventKeys)}[{i}]";
                if (string.IsNullOrWhiteSpace(eventKeys[i]))
                    issues.Add(new SelfCheckIssue(path, SelfCheckIssueKind.Error, "ключ события пустой."));
                else if (!seen.Add(eventKeys[i]))
                    issues.Add(new SelfCheckIssue(path, SelfCheckIssueKind.Error,
                        $"ключ события «{eventKeys[i]}» повторяется."));
            }
        }
    }
}
#endif
