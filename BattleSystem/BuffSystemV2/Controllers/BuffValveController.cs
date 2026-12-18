using Vortex.BattleSystem.BuffSystemV2.Logics;
using Vortex.BattleSystem.BuffSystemV2.Model;
using Vortex.BattleSystem.CoreV2.Abstractions;
using Vortex.BattleSystem.CoreV2.Controllers;
using Vortex.BattleSystem.CoreV2.Model;
using Vortex.BattleSystem.CoreV2.Model.Enums;

namespace Vortex.BattleSystem.BuffSystemV2.Controllers
{
    /// <summary>
    /// Правило клапана снятия (ТЗ 1.2, 2.5; И-Б5, И-Б6): запрос снятия логикой по матрице записи (автор — текущий
    /// вызов контекста), открытие правилами без автора (сила 0); первый открывает, повтор — без эффекта, факт
    /// «повтор запроса снятия». Закрыть клапан нельзя.
    /// </summary>
    /// <remarks>
    /// Тело правила одно — <see cref="TryOpen"/>; правило силы 0 — только <see cref="OpenIfZeroPower"/>; факт
    /// повтора пишет вызывающая операция. Исполнения снятия в конце вызова капсулы здесь нет — итерация 8. Ядро
    /// однопоточно: операции не потокобезопасны.
    /// </remarks>
    public static class BuffValveController
    {
        /// <summary>
        /// Запросить снятие своего экземпляра. Автор открытия — текущий вызов контекста (слот логики); повторный запрос
        /// при открытом клапане — без эффекта, факт отладки
        /// </summary>
        /// <param name="state">Состояние доступа логики</param>
        /// <param name="call">Вход текущего обращения</param>
        /// <exception cref="System.InvalidOperationException">Вид обращения не допускает запроса снятия; текущего вызова
        /// нет</exception>
        public static void RequestRemoval(this in BuffLogicState state, in CapsuleCall call)
        {
            var ctx = call.Context;
            CallWriteMatrix.RequireOwnState(ctx);
            var instance = state.Instance;
            if (instance.TryOpen(ctx.CurrentAuthor))
                ctx.AddFact(FactKind.RemovalRequestRepeated, call.Source, call.Bearer, instance.Id, instance.PresetId);
        }

        /// <summary>
        /// Применить правило силы 0 в расчёте: при силе 0 открыть клапан правилами баффов (без автора); уже открыт —
        /// без эффекта, факт правил (без автора). При силе больше 0 — ничего
        /// </summary>
        /// <param name="instance">Экземпляр</param>
        /// <param name="ctx">Контекст расчёта</param>
        internal static void ApplyZeroPowerRule(this BuffInstance instance, CalculationContext ctx)
        {
            if (instance.OpenIfZeroPower())
                ctx.AddRulesFact(FactKind.RemovalRequestRepeated, null, null, instance.Id, instance.PresetId);
        }

        /// <summary>
        /// Правило силы 0 (И-Б5) — единственное место: при силе 0 открыть клапан без автора. Зовут создание экземпляра
        /// и <see cref="ApplyZeroPowerRule"/>; факт повтора пишет вызывающий
        /// </summary>
        /// <param name="instance">Экземпляр</param>
        /// <returns>Сила 0, а клапан уже был открыт — повтор без эффекта</returns>
        internal static bool OpenIfZeroPower(this BuffInstance instance) =>
            instance.Power == 0 && instance.TryOpen(LogicAuthor.None);

        /// <summary>
        /// Правило клапана: открыть с автором, если закрыт («первый открывает»); открытый не меняется. Факт повтора
        /// пишет вызывающий
        /// </summary>
        /// <param name="instance">Экземпляр</param>
        /// <param name="author">Автор открытия; <see cref="LogicAuthor.None"/> — правила баффов</param>
        /// <returns>Клапан уже был открыт — повтор без эффекта</returns>
        internal static bool TryOpen(this BuffInstance instance, LogicAuthor author)
        {
            if (instance.Valve.IsOpen)
                return true;
            instance.SetValve(RemovalValve.Open(author));
            return false;
        }
    }
}
