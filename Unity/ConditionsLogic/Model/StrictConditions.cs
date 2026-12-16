using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Core.ConditionsLogic.Model;

namespace Vortex.Unity.ConditionsLogic.Model
{
    /// <summary>
    /// Сериализуемая строгая группа (<see cref="StrictGroup"/>): AND или OR с проверкой всей цепочки и подпиской
    /// на все условия. Имя группы — организационное, на логику не влияет.
    /// </summary>
    [Serializable, HideReferenceObjectPicker]
    public class StrictConditions : StrictGroup
    {
        [SerializeField] private string name;

        [SerializeField, EnumToggleButtons] private GroupMode mode = GroupMode.And;

        // НЕ Array.Empty<>() — общий синглтон при [SerializeReference] даёт алиас между экземплярами
        // (Odin рисует «Reference to …»). Свежий массив на экземпляр.
        [SerializeReference] private ConditionLogic[] conditions = new ConditionLogic[0];

        /// <summary>Имя группы — для людей (инспектор, монитор)</summary>
        public string Name => name;

        public override GroupMode Mode => mode;

        public override IReadOnlyList<ConditionLogic> Conditions => conditions;
    }
}
