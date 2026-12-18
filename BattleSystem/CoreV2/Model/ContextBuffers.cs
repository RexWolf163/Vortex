using System.Collections.Generic;
using Vortex.BattleSystem.CoreV2.Abstractions;

namespace Vortex.BattleSystem.CoreV2.Model
{
    /// <summary>
    /// Заимствуемые списки расчёта по уровню: капсулы (реакторы, опрашиваемые), объекты (цели, участники), поля
    /// и множители (шкала 10⁶, сортировка при сведении и пересчёте). Уровень — длина стека вызовов плюс глубина кадров
    /// (<c>CallStack.Count + Depth</c>, отклонение О-92), не глубина кадра: опрос держит список на одном уровне, а
    /// кадры и вызовы внутри него берут списки уровнем выше. Список уровня создаётся при первом обращении и затем
    /// переиспользуется — на вызов без выделений. Выдаётся очищенным: содержимое прошлого заимствования того же уровня
    /// теряется. Только хранение; принадлежит одному контексту расчёта (не статика). Не сохраняется.
    /// </summary>
    internal sealed class ContextBuffers
    {
        private readonly List<List<CapsuleRef>> _capsules = new();
        private readonly List<List<object>> _objects = new();
        private readonly List<List<ParameterField>> _fields = new();
        private readonly List<List<long>> _multipliers = new();

        /// <summary>Очищенный список капсул для уровня</summary>
        /// <param name="depth">Уровень: длина стека вызовов плюс глубина кадров, от 0</param>
        internal List<CapsuleRef> RentCapsules(int depth) => Rent(_capsules, depth);

        /// <summary>Очищенный список объектов для уровня</summary>
        /// <param name="depth">Уровень: длина стека вызовов плюс глубина кадров, от 0</param>
        internal List<object> RentObjects(int depth) => Rent(_objects, depth);

        /// <summary>Очищенный список полей для уровня</summary>
        /// <param name="depth">Уровень: длина стека вызовов плюс глубина кадров, от 0</param>
        internal List<ParameterField> RentFields(int depth) => Rent(_fields, depth);

        /// <summary>Очищенный список множителей (шкала 10⁶) для уровня</summary>
        /// <param name="depth">Уровень: длина стека вызовов плюс глубина кадров, от 0</param>
        internal List<long> RentMultipliers(int depth) => Rent(_multipliers, depth);

        private static List<T> Rent<T>(List<List<T>> stack, int depth)
        {
            while (stack.Count <= depth)
                stack.Add(new List<T>());
            var list = stack[depth];
            list.Clear();
            return list;
        }
    }
}
