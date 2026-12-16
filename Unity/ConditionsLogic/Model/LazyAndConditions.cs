using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Core.ConditionsLogic.Model;

namespace Vortex.Unity.ConditionsLogic.Model
{
    /// <summary>
    /// Сериализуемая группа с ленивым AND без возврата (<see cref="LazyAndGroup"/>): подписан только первый
    /// невыполненный («блокер»). Имя группы — организационное, на логику не влияет.
    /// </summary>
    [Serializable, HideReferenceObjectPicker]
    public class LazyAndConditions : LazyAndGroup
    {
        [SerializeField] private string name;

        // НЕ Array.Empty<>() — общий синглтон при [SerializeReference] даёт алиас между экземплярами
        // (Odin рисует «Reference to …»). Свежий массив на экземпляр.
        [SerializeReference] private ConditionLogic[] conditions = new ConditionLogic[0];

        /// <summary>Имя группы — для людей (инспектор, монитор)</summary>
        public string Name => name;

        public override IReadOnlyList<ConditionLogic> Conditions => conditions;
    }
}
