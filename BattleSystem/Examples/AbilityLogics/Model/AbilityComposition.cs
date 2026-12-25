using System.Collections.Generic;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.ImpactRules.Logics;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Model
{
    /// <summary>
    /// Состав способности: что стоит в её слотах, разобранное один раз, и какие правила сочетания логик при этом
    /// нарушены. После сборки не меняется.
    /// </summary>
    internal sealed class AbilityComposition
    {
        private readonly IReadOnlyDictionary<SlotLogic, LogicConditions> _conditions;

        /// <summary>Состав способности</summary>
        /// <param name="targetKinds">Виды цели без повторов</param>
        /// <param name="hits">Удары с вкладами</param>
        /// <param name="conditions">Условия логик, над которыми они стоят</param>
        /// <param name="hitCount">Число ударов плана</param>
        /// <param name="valueSources">Логики с числами для показа</param>
        /// <param name="violations">Нарушенные правила</param>
        internal AbilityComposition(IReadOnlyList<TargetKind> targetKinds, IReadOnlyList<HitComposition> hits,
            IReadOnlyDictionary<SlotLogic, LogicConditions> conditions, int hitCount,
            IReadOnlyList<IAbilityValueSource> valueSources, IReadOnlyList<string> violations)
        {
            TargetKinds = targetKinds;
            Hits = hits;
            _conditions = conditions;
            HitCount = hitCount;
            ValueSources = valueSources;
            Violations = violations;
        }

        /// <summary>Виды цели всех логик: один вид — один экземпляр, в порядке слотов</summary>
        internal IReadOnlyList<TargetKind> TargetKinds { get; }

        /// <summary>Логики удара с вкладами, в порядке слотов</summary>
        internal IReadOnlyList<HitComposition> Hits { get; }

        /// <summary>Сколько раз бьёт план применения; у чужого плана — 0</summary>
        internal int HitCount { get; }

        /// <summary>Логики с числами для показа: по порядку слотов, цены — в конце</summary>
        internal IReadOnlyList<IAbilityValueSource> ValueSources { get; }

        /// <summary>Нарушенные правила, по строке на нарушение; состав верен — пусто</summary>
        internal IReadOnlyList<string> Violations { get; }

        /// <summary>Условия логики; над ней их нет — <see cref="LogicConditions.None"/></summary>
        /// <param name="logic">Логика из поведения способности</param>
        internal LogicConditions GetConditions(SlotLogic logic) =>
            _conditions.TryGetValue(logic, out var conditions) ? conditions : LogicConditions.None;
    }
}
