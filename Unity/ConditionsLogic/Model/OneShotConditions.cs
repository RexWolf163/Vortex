using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Core.ConditionsLogic.Model;

namespace Vortex.Unity.ConditionsLogic.Model
{
    /// <summary>
    /// Сериализуемая разовая группа (<see cref="OneShotGroup"/>): AND или OR, проверка только в момент вызова
    /// владельцем, без подписок. Свёртка между несколькими группами — у владельца
    /// (например, <c>groups.All(g =&gt; g.Check())</c>). Имя группы — организационное, на логику не влияет.
    /// </summary>
    [Serializable, HideReferenceObjectPicker]
    public class OneShotConditions : OneShotGroup
    {
        [SerializeField] private string name;

        [SerializeField, EnumToggleButtons] private GroupMode mode = GroupMode.And;

        // НЕ Array.Empty<>() — общий синглтон при [SerializeReference] даёт алиас между экземплярами
        // (Odin рисует «Reference to …»). Свежий массив на экземпляр.
        [SerializeReference] private ConditionLogic[] conditions = new ConditionLogic[0];

        /// <summary>Имя группы — для людей (инспектор)</summary>
        public string Name => name;

        public override GroupMode Mode => mode;

        public override IReadOnlyList<ConditionLogic> Conditions => conditions;
    }
}
