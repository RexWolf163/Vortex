using System.Collections.Generic;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Model
{
    /// <summary>
    /// Состав способности: что стоит в её слотах, разобранное один раз, и какие правила сочетания логик при этом
    /// нарушены. После сборки не меняется.
    /// </summary>
    internal sealed class AbilityComposition
    {
        /// <summary>Состав способности</summary>
        /// <param name="targetKinds">Виды цели без повторов</param>
        /// <param name="hits">Удары с вкладами</param>
        /// <param name="hitCount">Число ударов плана</param>
        /// <param name="violations">Нарушенные правила</param>
        internal AbilityComposition(IReadOnlyList<TargetKind> targetKinds, IReadOnlyList<HitComposition> hits,
            int hitCount, IReadOnlyList<string> violations)
        {
            TargetKinds = targetKinds;
            Hits = hits;
            HitCount = hitCount;
            Violations = violations;
        }

        /// <summary>Виды цели всех логик: один вид — один экземпляр, в порядке слотов</summary>
        internal IReadOnlyList<TargetKind> TargetKinds { get; }

        /// <summary>Логики удара с вкладами, в порядке слотов</summary>
        internal IReadOnlyList<HitComposition> Hits { get; }

        /// <summary>Сколько раз бьёт план применения; у чужого плана — 0</summary>
        internal int HitCount { get; }

        /// <summary>Нарушенные правила, по строке на нарушение; состав верен — пусто</summary>
        internal IReadOnlyList<string> Violations { get; }
    }
}
