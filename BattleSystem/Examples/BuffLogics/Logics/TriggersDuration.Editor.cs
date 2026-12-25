#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using Sirenix.OdinInspector.Editor;
using Vortex.BattleSystem.Examples.AbilityLogics.Bus;
using Vortex.BattleSystem.Examples.BuffLogics.Abstractions;
using Vortex.BattleSystem.ImpactRules.Logics;

namespace Vortex.BattleSystem.Examples.BuffLogics.Logics
{
    /// <summary>
    /// Редакторная часть счётчика срабатываний: заголовок, в котором видно, чьи срабатывания он считает. Данные не
    /// меняет.
    /// </summary>
    public sealed partial class TriggersDuration
    {
        /// <summary>Заголовок слота: «TriggersDuration 2 → Bleeding»; вне списка слотов — без стрелки</summary>
        /// <param name="property">Свойство инспектора внутри слота этого счётчика</param>
        private string GetCounterTitle(InspectorProperty property)
        {
            var title = $"{nameof(TriggersDuration)} {Count}";
            for (var parent = property; parent != null; parent = parent.Parent)
                if (parent.ValueEntry?.WeakSmartValue is IReadOnlyList<SlotLogic> slots && slots.Contains(this))
                    return $"{title} → {DescribeGoverned(AbilityLogicsBus.GetGoverned(slots, this))}";
            return title;
        }

        private static string DescribeGoverned(SlotLogic logic) => logic switch
        {
            null => "ниже нет логики",
            ITriggeredLogic { HasTriggers: true } => logic.GetType().Name,
            _ => $"у {logic.GetType().Name} срабатываний нет"
        };
    }
}
#endif
