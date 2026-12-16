#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Vortex.Sdk.Choreography.Conditions;
using Vortex.Sdk.Choreography.Model;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.Sdk.Choreography.Handlers
{
    /// <summary>
    /// Самопроверка хореографа (только чтение): схема (вложенно), слот политики, слои точек против словаря, компоненты
    /// слоёв (вне слоя, время точки: читающий без объявляющего, несколько объявляющих), белый список ключей и
    /// потребители шины в иерархии (Inv-5).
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

            CheckLayers(issues);
            CheckEventKeys(issues);
            CheckConsumers(issues);
            return issues;
        }

        /// <summary>
        /// Слои: длина списка = словарь; у начальной точки слоя нет; слой — под хореографом, не внутри другого слоя, с
        /// путём, равным своей точке, без повторов, группы пути включены; слои под хореографом вне списка — ошибка (нет
        /// точки или не нажат Sync); компоненты вне всякого слоя; время точки по слою.
        /// </summary>
        private void CheckLayers(List<SelfCheckIssue> issues)
        {
            var points = scheme.Points;
            if (layers.Length != points.Count)
                issues.Add(new SelfCheckIssue(nameof(layers), SelfCheckIssueKind.Error,
                    $"слоёв в списке {layers.Length}, точек в словаре {points.Count} — нажать Sync."));

            var listed = new HashSet<ChoreographyPoint>();
            for (var p = 0; p < layers.Length; p++)
            {
                var layer = layers[p];
                if (layer == null)
                    continue;

                var path = $"{nameof(layers)}[{p}]";
                if (p == ChoreographyScheme.DefaultPointIndex)
                    issues.Add(new SelfCheckIssue(path, SelfCheckIssueKind.Error,
                        $"у начальной точки {ChoreographyScheme.DefaultPointName} не бывает слоя."));
                if (!listed.Add(layer))
                    issues.Add(new SelfCheckIssue(path, SelfCheckIssueKind.Error,
                        $"слой «{layer.name}» стоит в списке дважды."));
                var layerPath = LayerPath(layer.transform);
                if (layerPath == null)
                    issues.Add(new SelfCheckIssue(path, SelfCheckIssueKind.Error,
                        $"слой «{layer.name}» — не под хореографом."));
                else
                {
                    if (layer.transform.parent.GetComponentInParent<ChoreographyPoint>(true) is { } outer &&
                        outer.transform.IsChildOf(transform))
                        issues.Add(new SelfCheckIssue(path, SelfCheckIssueKind.Error,
                            $"слой «{layerPath}» внутри слоя «{outer.name}» — слои не вкладываются."));
                    if (p < points.Count && !string.Equals(layerPath, points[p], StringComparison.Ordinal))
                        issues.Add(new SelfCheckIssue(path, SelfCheckIssueKind.Error,
                            $"слой «{layerPath}» стоит на точке «{points[p]}» — пути расходятся, нажать Sync."));
                    for (var group = layer.transform.parent; group != transform; group = group.parent)
                        if (!group.gameObject.activeSelf)
                            issues.Add(new SelfCheckIssue(path, SelfCheckIssueKind.Error,
                                $"группа «{group.name}» слоя «{layerPath}» выключена — слой не включится."));
                }

                CheckLayerTime(issues, path, layer);
            }

            // Слой без точки словаря — одна ошибка на слой (его компоненты отдельно не перечисляются)
            var unlinked = new HashSet<ChoreographyPoint>();
            var pointNames = new HashSet<string>(points, StringComparer.Ordinal);
            foreach (var (layerPath, layer) in CollectLayers())
                if (!listed.Contains(layer) && unlinked.Add(layer))
                    issues.Add(new SelfCheckIssue(nameof(layers), SelfCheckIssueKind.Error,
                        pointNames.Contains(layerPath)
                            ? $"слой «{layerPath}» не стоит в списке слоёв — нажать Sync."
                            : $"слой «{layerPath}» не связан с точкой словаря: точки «{layerPath}» в схеме нет — " +
                              "слой никогда не включится. Добавить точку (кнопка «Связать несвязанные слои») или " +
                              "переименовать слой."));

            foreach (var item in GetComponentsInChildren<ChoreographyStageItem>(true))
            {
                var layer = item.GetComponentInParent<ChoreographyPoint>(true);
                if (item.GetComponentInParent<Choreographer>(true) == this && layer == null)
                    issues.Add(new SelfCheckIssue(nameof(layers), SelfCheckIssueKind.Error,
                        $"компонент {item.GetType().Name} на «{item.name}» вне слоя точки — он никогда не заработает."));
            }
        }

        /// <summary>
        /// Время точки по компонентам слоя (с выключенными дочерними объектами — без них: в точке они не участвуют):
        /// читающий без объявляющего — ошибка; объявляющих больше одного — предупреждение (в канале будет максимум).
        /// </summary>
        private static void CheckLayerTime(List<SelfCheckIssue> issues, string path, ChoreographyPoint layer)
        {
            var readers = 0;
            var setters = 0;
            foreach (var item in layer.GetComponentsInChildren<ChoreographyStageItem>(true))
            {
                if (!item.enabled || !IsActiveUnder(item.transform, layer.transform))
                    continue;
                if (item.ReadsStageTime)
                    readers++;
                if (item.DeclaresStageTime)
                    setters++;
            }

            if (readers > 0 && setters == 0)
                issues.Add(new SelfCheckIssue(path, SelfCheckIssueKind.Error,
                    $"слой «{layer.name}»: длительность берётся из канала времени, но время точки никто не объявляет."));
            if (setters > 1)
                issues.Add(new SelfCheckIssue(path, SelfCheckIssueKind.Warning,
                    $"слой «{layer.name}»: время объявляют {setters} компонента — в канале будет максимум."));
        }

        /// <summary>Объект включён сам и все его родители до слоя (сам слой не учитывается: он выключен вне точки).</summary>
        private static bool IsActiveUnder(Transform item, Transform layer)
        {
            for (var t = item; t != null && t != layer; t = t.parent)
                if (!t.gameObject.activeSelf)
                    return false;
            return true;
        }

        /// <summary>
        /// Потребители шины в иерархии хореографа с прямой ссылкой на него (хэндлеры — компоненты; условия —
        /// в <c>[SerializeReference]</c> любых компонентов): ключ из белого списка; у каждого ключа списка есть потребитель.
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
                    if (property.managedReferenceValue is ChoreographyEventCondition condition)
                        CheckConsumer(issues, usedKeys, condition.EditorChoreographer, condition.EditorKey,
                            $"условие на «{behaviour.name}» ({property.propertyPath})");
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
