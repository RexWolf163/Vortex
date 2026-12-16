using System;
using Vortex.Core.ConditionsLogic.Logic;

namespace Vortex.Core.ConditionsLogic.Model
{
    /// <summary>
    /// Строгая группа: AND или OR (<see cref="Mode"/>) с проверкой всей цепочки. Пустая группа выполнена.
    ///
    /// Каждая проверка проверяет все условия, даже если ответ уже определён, и подписывает все условия группы
    /// (<see cref="ReactiveConditionsGroup.InitAllListeners"/>). Поэтому владельца будит изменение ЛЮБОГО
    /// условия — в том числе откат уже выполненного, которого не видит <see cref="LazyAndGroup"/>. Подписки
    /// держатся до <see cref="ReactiveConditionsGroup.DisposeListeners"/> владельца — и при выполненной группе.
    /// </summary>
    [Serializable]
    public abstract class StrictGroup : ReactiveConditionsGroup
    {
        /// <summary>Свёртка группы</summary>
        public abstract GroupMode Mode { get; }

        public sealed override bool Check()
        {
            var result = ConditionsFold.Full(Mode, Conditions);
            InitAllListeners();
            return result;
        }
    }
}
