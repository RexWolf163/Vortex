using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Core.ConditionsLogic.Logic;
using Vortex.Core.ConditionsLogic.Model;

namespace Vortex.Unity.ConditionsLogic.Model
{
    /// <summary>
    /// Составное условие: сворачивает вложенные условия по выбранному <see cref="ConditionMode"/> — OR / NOT(NOR) /
    /// XOR / AND (свёртка — <see cref="ConditionsFold.Gate"/>). Даёт произвольную логику внутри группы:
    /// например, OR внутри ленивой AND-группы, не превращая всю группу в OR. Вложения произвольны — гейт может
    /// содержать другой гейт, так собираются деревья. Режим NOT над одним вложенным — отрицание условия.
    ///
    /// Подписки — на ВСЕ вложенные: в любом режиме ответ может измениться от любого из них. Ленивую политику
    /// группы-владельца это не ломает: для группы гейт — одно условие.
    /// </summary>
    [Serializable]
    public class LogicGateCondition : UnityConditionLogic
    {
        [SerializeField, EnumToggleButtons, HideLabel]
        [InfoBox("OR: истинно любое.   NOT: не истинно ни одно (NOR).   XOR: истинно ровно одно.   AND: истинны все.")]
        private ConditionMode mode = ConditionMode.Or;

        // НЕ Array.Empty<>() — общий синглтон при [SerializeReference] даёт алиас между экземплярами
        // (Odin рисует «Reference to …»). Свежий массив на экземпляр.
        [SerializeReference]
        private ConditionLogic[] conditions = new ConditionLogic[0];

        /// <summary>Режим свёртки</summary>
        public ConditionMode Mode => mode;

        /// <summary>Вложенные условия в порядке проверки</summary>
        public IReadOnlyList<ConditionLogic> Conditions => conditions;

        public override bool Check() => ConditionsFold.Gate(mode, conditions);

        public override void InitListeners()
        {
            foreach (var condition in conditions)
                condition.InitListeners();
        }

        public override void DisposeListeners()
        {
            foreach (var condition in conditions)
                condition.DisposeListeners();
        }
    }
}
