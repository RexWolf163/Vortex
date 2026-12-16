#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.Sdk.Choreography.Model;
using Vortex.Sdk.Choreography.TimeLinks;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.Sdk.Choreography.Handlers
{
    /// <summary>
    /// Самопроверка оси: сеттеры времени по этапам её свитчера — в одном состоянии больше одного сеттера
    /// (в канале будет максимум их объявлений) и сеттер в начальной точке (вне прогона объявления игнорируются).
    /// Оба случая — предупреждения.
    /// </summary>
    /// <remarks>
    /// Сеттеры одной точки на разных осях проверяет хореограф; прочие правила состояний (клапан, связь, хозяин,
    /// сосед) — тоже он.
    /// </remarks>
    public partial class ChoreographyAxis
    {
        /// <inheritdoc />
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>();
            if (switcher == null)
            {
                issues.Add(new SelfCheckIssue(nameof(switcher), SelfCheckIssueKind.NoContext,
                    "свитчер не задан — сеттеры по этапам не посчитать."));
                return issues;
            }

            var states = switcher.States;
            for (var s = 0; s < states.Length; s++)
            {
                var items = states[s].StateItems;
                if (items == null)
                    continue;

                var setters = 0;
                foreach (var item in items)
                    if (item is ChoreographyTimeLink { Role: ChoreographyTimeLinkRole.Setter })
                        setters++;

                if (s == ChoreographyScheme.DefaultPointIndex && setters > 0)
                    issues.Add(new SelfCheckIssue($"{nameof(switcher)}.States[{s}]", SelfCheckIssueKind.Warning,
                        $"этап «{states[s].Name}»: сеттер времени в начальной точке не работает — вне прогона " +
                        "хореограф объявления игнорирует."));

                if (setters > 1)
                    issues.Add(new SelfCheckIssue($"{nameof(switcher)}.States[{s}]", SelfCheckIssueKind.Warning,
                        $"этап «{states[s].Name}»: сеттеров времени {setters} — в канале будет максимум."));
            }

            return issues;
        }
    }
}
#endif
