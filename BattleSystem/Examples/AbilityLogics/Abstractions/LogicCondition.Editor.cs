#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using Sirenix.OdinInspector.Editor;
using Vortex.BattleSystem.Examples.AbilityLogics.Logics;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.Unity.DataTestsSystem.SelfCheck;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Abstractions
{
    /// <summary>
    /// Редакторная часть условия: заголовок, в котором видно, на какую логику оно действует, и самопроверка числа.
    /// Данные не меняет.
    /// </summary>
    public abstract partial class LogicCondition
    {
        /// <summary>Видов обращения нет, число годно</summary>
        /// <param name="issues">Замечания — дописывать в конец</param>
        protected sealed override void SelfCheckParameters(List<SelfCheckIssue> issues)
        {
            KindSelfCheck.CheckAnswered(issues, this);
            KindSelfCheck.CheckValues(issues, this);
        }

        /// <summary>Заголовок слота: «Chance 30% → ApplyBuff «Paralysis»»; вне списка слотов — без стрелки</summary>
        /// <param name="property">Свойство инспектора внутри слота этого условия</param>
        private string GetConditionTitle(InspectorProperty property)
        {
            var title = $"{GetType().Name} {Percent}%";
            for (var parent = property; parent != null; parent = parent.Parent)
                if (parent.ValueEntry?.WeakSmartValue is IList slots && slots.Contains(this))
                    return $"{title} → {GetGoverned(slots)}";
            return title;
        }

        private string GetGoverned(IList slots)
        {
            for (var i = slots.IndexOf(this) + 1; i < slots.Count; i++)
                switch (slots[i])
                {
                    case IGoverningLogic:
                        continue;
                    case IConditionUser user when (user.AllowedConditions & Kind) != ConditionKinds.None:
                        return user is ApplyBuff buff ? buff.ConditionTitle : user.GetType().Name;
                    case { } logic:
                        return $"на {logic.GetType().Name} не действует";
                    default:
                        return "пустой слот";
                }

            return "ниже нет логики";
        }
    }
}
#endif
