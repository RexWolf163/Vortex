#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using Spine;
using Spine.Unity;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.SpineExtensions.Links.AnimationChains.Model
{
    /// <summary>
    /// Самопроверка цепочки (только чтение). Простой сериализуемый класс корнем обхода не является: держатель
    /// добавляет замечания вызовом <c>issues.AddNested("поле", chain)</c>. Тот же метод — источник плашек инспектора
    /// </summary>
    /// <remarks>
    /// Имена сверяются с данными скелета (<c>SkeletonDataAsset</c>); нет данных — <see cref="SelfCheckIssueKind.NoContext"/>
    /// и имена не проверяются. Условие, равное целевой, — не замечание
    /// </remarks>
    public sealed partial class AnimationChain : ISelfCheck
    {
        /// <inheritdoc />
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>();

            SkeletonData data = null;
            if (skeleton == null)
                issues.Add(new SelfCheckIssue(nameof(skeleton), SelfCheckIssueKind.Error,
                    "скелет не назначен или уничтожен."));
            else if (!SpineSkeletonLookup.IsSpineSkeleton(skeleton))
                issues.Add(new SelfCheckIssue(nameof(skeleton), SelfCheckIssueKind.Error,
                    $"«{skeleton.GetType().Name}» — не скелет Spine (нужен компонент с данными скелета и состоянием " +
                    "анимации на нём или на соседнем компоненте)."));
            else
            {
                var asset = ((IHasSkeletonDataAsset)skeleton).SkeletonDataAsset;
                data = asset != null ? asset.GetSkeletonData(true) : null;
                if (data == null)
                    issues.Add(new SelfCheckIssue(nameof(skeleton), SelfCheckIssueKind.NoContext,
                        "данные скелета не назначены или не читаются — имена анимаций не проверены."));
            }

            if (channel < 0)
                issues.Add(new SelfCheckIssue(nameof(channel), SelfCheckIssueKind.Error, "канал отрицательный."));

            if (string.IsNullOrEmpty(target))
                issues.Add(new SelfCheckIssue(nameof(target), SelfCheckIssueKind.Error, "целевая анимация не задана."));
            else
                CheckName(issues, data, nameof(target), target);

            if (!string.IsNullOrEmpty(defaultIncoming))
                CheckName(issues, data, nameof(defaultIncoming), defaultIncoming);

            var conditions = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < entries.Length; i++)
            {
                var entry = entries[i];
                var path = $"{nameof(entries)}[{i}]";

                if (string.IsNullOrEmpty(entry.Condition))
                    issues.Add(new SelfCheckIssue($"{path}.condition", SelfCheckIssueKind.Error,
                        "условие не задано — строка не срабатывает."));
                else if (!conditions.Add(entry.Condition))
                    issues.Add(new SelfCheckIssue($"{path}.condition", SelfCheckIssueKind.Error,
                        $"условие «{entry.Condition}» повторяется — строка не срабатывает (срабатывает первая)."));
                else
                    CheckName(issues, data, $"{path}.condition", entry.Condition);

                if (!string.IsNullOrEmpty(entry.Incoming))
                    CheckName(issues, data, $"{path}.incoming", entry.Incoming);
            }

            return issues;
        }

        /// <summary>Непустое имя есть в данных скелета; без данных — не проверяется</summary>
        private static void CheckName(List<SelfCheckIssue> issues, SkeletonData data, string path, string name)
        {
            if (data != null && data.FindAnimation(name) == null)
                issues.Add(new SelfCheckIssue(path, SelfCheckIssueKind.Error, $"анимации «{name}» нет в скелете."));
        }
    }
}
#endif
