using System;
using Vortex.Core.ConditionsLogic.Logic;

namespace Vortex.Core.ConditionsLogic.Model
{
    /// <summary>
    /// Разовая группа: AND или OR (<see cref="Mode"/>), проверяется строго по внешнему сигналу — в момент вызова
    /// <see cref="ConditionsGroup.Check"/> владельцем (наполнение витрины, выдача фразы, запуск миниигры).
    /// Пустая группа выполнена.
    ///
    /// Подписок не ставит и не снимает: <see cref="ConditionLogic.InitListeners"/> не вызывается ни при какой
    /// проверке, отслеживания нет. Проверка — с досрочным выходом. Нужна реакция на изменение условий —
    /// <see cref="LazyAndGroup"/> или <see cref="StrictGroup"/>.
    /// </summary>
    [Serializable]
    public abstract class OneShotGroup : ConditionsGroup
    {
        /// <summary>Свёртка группы</summary>
        public abstract GroupMode Mode { get; }

        public sealed override bool Check() => ConditionsFold.ShortCircuit(Mode, Conditions);
    }
}
