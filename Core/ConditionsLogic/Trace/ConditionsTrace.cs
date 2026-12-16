using System.Collections.Generic;
using Vortex.Core.ConditionsLogic.Model;

namespace Vortex.Core.ConditionsLogic.Trace
{
    /// <summary>
    /// Точка наблюдения за проверкой условий. Все схемы свёртки (группы, гейты) проверяют вложенное условие
    /// только через <see cref="CheckAt"/>, поэтому наблюдатель видит дерево целиком.
    ///
    /// Наблюдатель один на всё приложение: его ставит владелец проверки (например, диагностика квестов) на
    /// время своей проверки и снимает по её окончании. Пакет наблюдателя не ставит; без наблюдателя
    /// <see cref="CheckAt"/> — просто вызов <see cref="ConditionLogic.Check"/>.
    /// </summary>
    public static class ConditionsTrace
    {
        /// <summary>Текущий наблюдатель; null — проверка не наблюдается</summary>
        public static IConditionsObserver Observer { get; set; }

        /// <summary>
        /// Проверка условия с индексом <paramref name="index"/> с уведомлением наблюдателя. Исключение из
        /// <see cref="ConditionLogic.Check"/> не перехватывается: пара Enter/Exit остаётся незакрытой, и владелец
        /// наблюдателя закрывает свой контекст сам.
        /// </summary>
        public static bool CheckAt(IReadOnlyList<ConditionLogic> conditions, int index)
        {
            Observer?.Enter(index);
            var result = conditions[index].Check();
            Observer?.Exit(result);
            return result;
        }
    }
}
