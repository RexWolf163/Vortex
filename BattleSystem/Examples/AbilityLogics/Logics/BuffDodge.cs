using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Logics
{
    /// <summary>
    /// Условие «уклонение от баффа»: цель может увернуться от баффа, который накладывает логика ниже. Условия нет — от
    /// баффа не уворачиваются.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Шанс — тот же, что у уклонения от удара: формула настроек боя, баффы цели и поправка из этого условия.
    /// Поправка 0 — шанс цели без изменений.</item>
    /// <item>Проверяется раньше шанса наложения и отдельно от уклонения от удара: увернувшаяся от удара цель бафф
    /// получить может, если режиму наложения попадание не нужно.</item>
    /// <item>Имя поля заморожено: на нём держатся данные пресетов.</item>
    /// </list>
    /// </remarks>
    [Serializable, Preserve]
    public sealed class BuffDodge : LogicCondition
    {
        [SerializeField, Tooltip("Поправка к шансу цели увернуться от баффа, процентные пункты: минус — наложить легче, " +
                                 "0 — шанс цели без изменений.")]
        private int adjustment;

        /// <summary>Описание условия с текущей поправкой</summary>
        public override string Description => adjustment == 0
            ? "От баффа ниже цель может увернуться."
            : $"От баффа ниже цель может увернуться; поправка к её шансу {adjustment:+0;-0} п. п.";

        /// <inheritdoc />
        internal override ConditionKinds Kind => ConditionKinds.BuffDodge;

        /// <summary>Поправка, целые процентные пункты</summary>
        internal override int Percent => adjustment;

        /// <summary>Годна любая поправка, как и у уклонения от удара</summary>
        private protected override void CheckValues(List<ValueProblem> problems)
        {
        }
    }
}
