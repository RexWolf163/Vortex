using System.Collections.Generic;
using Vortex.Core.ConditionsLogic.Model;
using Vortex.Core.ConditionsLogic.Trace;

namespace Vortex.Core.ConditionsLogic.Logic
{
    /// <summary>
    /// Свёртка набора условий в один ответ. Только вычисление: подписками не управляет — это решает схема
    /// (группа или гейт), которая вызывает свёртку. Каждое условие проверяется через
    /// <see cref="ConditionsTrace.CheckAt"/>.
    /// </summary>
    public static class ConditionsFold
    {
        /// <summary>
        /// Свёртка составного условия по <see cref="ConditionMode"/> с досрочным выходом: проверка
        /// останавливается, как только ответ определён. Пустой набор — по логике режима.
        /// </summary>
        public static bool Gate(ConditionMode mode, IReadOnlyList<ConditionLogic> conditions)
        {
            switch (mode)
            {
                case ConditionMode.Or:
                    for (var i = 0; i < conditions.Count; i++)
                        if (ConditionsTrace.CheckAt(conditions, i))
                            return true;
                    return false;

                case ConditionMode.Not: // NOR — ни одно не истинно
                    for (var i = 0; i < conditions.Count; i++)
                        if (ConditionsTrace.CheckAt(conditions, i))
                            return false;
                    return true;

                case ConditionMode.Xor: // ровно одно истинно (выход при втором true)
                    var trueCount = 0;
                    for (var i = 0; i < conditions.Count; i++)
                        if (ConditionsTrace.CheckAt(conditions, i) && ++trueCount > 1)
                            return false;
                    return trueCount == 1;

                case ConditionMode.And:
                    for (var i = 0; i < conditions.Count; i++)
                        if (!ConditionsTrace.CheckAt(conditions, i))
                            return false;
                    return true;

                default:
                    return false;
            }
        }

        /// <summary>
        /// Свёртка группы по <see cref="GroupMode"/> с досрочным выходом: проверка останавливается, как только
        /// ответ определён. Пустая группа выполнена.
        /// </summary>
        public static bool ShortCircuit(GroupMode mode, IReadOnlyList<ConditionLogic> conditions)
        {
            if (conditions.Count == 0)
                return true;

            var stopOn = mode == GroupMode.Or;
            for (var i = 0; i < conditions.Count; i++)
                if (ConditionsTrace.CheckAt(conditions, i) == stopOn)
                    return stopOn;
            return !stopOn;
        }

        /// <summary>
        /// Свёртка группы по <see cref="GroupMode"/> с проверкой всей цепочки: каждое условие проверяется,
        /// даже если ответ уже определён. Пустая группа выполнена.
        /// </summary>
        public static bool Full(GroupMode mode, IReadOnlyList<ConditionLogic> conditions)
        {
            if (conditions.Count == 0)
                return true;

            var all = true;
            var any = false;
            for (var i = 0; i < conditions.Count; i++)
            {
                var result = ConditionsTrace.CheckAt(conditions, i);
                all &= result;
                any |= result;
            }

            return mode == GroupMode.And ? all : any;
        }
    }
}
