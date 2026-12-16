using System;
using Vortex.Core.ConditionsLogic.Trace;

namespace Vortex.Core.ConditionsLogic.Model
{
    /// <summary>
    /// Ленивое AND без возврата: группа выполнена, когда выполнены ВСЕ условия. Пустая группа выполнена.
    ///
    /// Проверка идёт слева направо и останавливается на первом невыполненном условии («блокере»). Перед
    /// проверкой каждого условия его подписки снимаются; подписывается только блокер, а подписки условий правее
    /// него снимаются без проверки (блокер мог сдвинуться влево — прежний остался бы подписан). Отсюда:
    /// <list type="bullet">
    /// <item>атомарность — активна одна подписка за раз;</item>
    /// <item>детерминированность — блокер однозначен (первый слева);</item>
    /// <item>«без возврата» — уже выполненные условия не слушаются: если такое условие снова станет ложным, это
    /// обнаружит только следующая проверка, разбуженная чем-то другим (обычно блокером).</item>
    /// </list>
    /// Когда блокер открывается, его подписка будит владельца, и повторная проверка сдвигает подписку на
    /// следующий блокер. Отслеживать откат выполненных условий — <see cref="StrictGroup"/>.
    /// </summary>
    [Serializable]
    public abstract class LazyAndGroup : ReactiveConditionsGroup
    {
        public sealed override bool Check()
        {
            var conditions = Conditions;
            for (var i = 0; i < conditions.Count; i++)
            {
                conditions[i].DisposeListeners();
                if (ConditionsTrace.CheckAt(conditions, i))
                    continue;
                conditions[i].InitListeners();
                for (var j = i + 1; j < conditions.Count; j++)
                    conditions[j].DisposeListeners();
                return false;
            }

            return true;
        }
    }
}
