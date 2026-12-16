using System;
using Sirenix.OdinInspector;
using Vortex.Core.ConditionsLogic.Model;

namespace Vortex.Unity.ConditionsLogic.Model
{
    /// <summary>
    /// Прослойка условия для инспектора: подписывает элемент списка именем типа, чтобы условие без собственных
    /// полей не схлопывалось в списке. База для доменных условий (квесты и прочие узкодоменные логики).
    /// </summary>
    [Serializable, HideReferenceObjectPicker]
    public abstract class UnityConditionLogic : ConditionLogic
    {
        [ShowInInspector, DisplayAsString, PropertyOrder(-100), HideLabel]
        private string Label => GetLabel();

        /// <summary>Надпись условия в инспекторе. По умолчанию — имя типа</summary>
        protected virtual string GetLabel() => GetType().Name;
    }
}
