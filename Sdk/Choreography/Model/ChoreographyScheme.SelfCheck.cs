#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.Sdk.Choreography.Model
{
    /// <summary>
    /// Самопроверка схемы (только чтение): начальная точка, имена точек, команды и индексы точек цепочек.
    /// </summary>
    /// <remarks>
    /// Схема — не корень обхода самопроверок: её замечания добавляет владелец (<c>AddNested</c>).
    /// </remarks>
    public sealed partial class ChoreographyScheme : ISelfCheck
    {
        /// <inheritdoc />
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>();
            CheckPoints(issues);
            CheckChains(issues);
            return issues;
        }

        /// <summary>Начальная точка на месте, имена точек годны и уникальны</summary>
        private void CheckPoints(List<SelfCheckIssue> issues)
        {
            if (points.Length == 0)
            {
                issues.Add(new SelfCheckIssue(nameof(points), SelfCheckIssueKind.Error,
                    $"нет начальной точки {DefaultPointName}."));
                return;
            }

            if (points[DefaultPointIndex] != DefaultPointName)
                issues.Add(new SelfCheckIssue($"{nameof(points)}[{DefaultPointIndex}]", SelfCheckIssueKind.Error,
                    $"начальная точка — «{points[DefaultPointIndex]}», должна быть {DefaultPointName}."));

            var seenNames = new HashSet<string>(StringComparer.Ordinal) { points[DefaultPointIndex] };
            for (var i = DefaultPointIndex + 1; i < points.Length; i++)
            {
                var path = $"{nameof(points)}[{i}]";
                if (!IsValidPointName(points[i]))
                    issues.Add(new SelfCheckIssue(path, SelfCheckIssueKind.Error,
                        $"имя точки «{points[i]}» пустое."));
                else if (!seenNames.Add(points[i]))
                    issues.Add(new SelfCheckIssue(path, SelfCheckIssueKind.Error,
                        $"имя точки «{points[i]}» повторяется."));
            }
        }

        /// <summary>Команды цепочек годны и уникальны, в каждой цепочке есть точки, индексы точек годны</summary>
        private void CheckChains(List<SelfCheckIssue> issues)
        {
            var seenCommands = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < chains.Length; i++)
            {
                var chain = chains[i];
                var path = $"{nameof(chains)}[{i}]";

                if (!IsValidCommand(chain.Command))
                    issues.Add(new SelfCheckIssue($"{path}.command", SelfCheckIssueKind.Error,
                        $"команда «{chain.Command}» пустая."));
                else if (!seenCommands.Add(chain.Command))
                    issues.Add(new SelfCheckIssue($"{path}.command", SelfCheckIssueKind.Error,
                        $"команда «{chain.Command}» повторяется."));

                if (chain.Points.Count == 0)
                    issues.Add(new SelfCheckIssue($"{path}.points", SelfCheckIssueKind.Error,
                        "в цепочке нет точек."));

                CheckChainPoints(issues, chain, path, points.Length);
            }
        }

        /// <summary>Индексы точек цепочки годны для словаря из <paramref name="pointCount"/> точек</summary>
        private static void CheckChainPoints(List<SelfCheckIssue> issues, ChoreographyChain chain, string path,
            int pointCount)
        {
            for (var j = 0; j < chain.Points.Count; j++)
                if (!IsValidChainPointIndex(chain.Points[j], pointCount))
                    issues.Add(new SelfCheckIssue($"{path}.points[{j}]", SelfCheckIssueKind.Error,
                        $"индекс точки {chain.Points[j]} — начальная точка или вне словаря ({pointCount} точек)."));
        }
    }
}
#endif
