using System;
using Vortex.BattleSystem.CoreV2.Model;
using Vortex.BattleSystem.CoreV2.Model.Enums;

namespace Vortex.BattleSystem.CoreV2.Controllers
{
    /// <summary>
    /// Предикат «логика заблокирована цепочкой» (ТЗ 1.1 «Цепочка источников»; И-Р3; отклонения О-61, О-88, О-96, О-97
    /// В2, О-99): автор уже на пути цепочки кадра или среди авторов записей логик на стеке вызовов. Цепочка — кадра;
    /// для <see cref="CallKind.Trigger"/> — кадра-причины: цепочка кадра срабатывания уже содержит автора постановки —
    /// он же вызванный слот (<c>FrameCycle</c>), поэтому само срабатывание сверяется с цепочкой причины, а реакции
    /// update вызванного слота в его кадре и его повторное срабатывание в дочернем кадре блокируются. Для
    /// <see cref="CallKind.Apply"/> сверка — по id слота (пресет + слот: у нового экземпляра новый id носителя, О-61),
    /// для прочих видов — по автору целиком (носитель + слот). Авторы на стеке — авторы записей логик
    /// (<see cref="CallEntry.IsLogic"/>) и авторы «от имени» записей капсул (<see cref="CallEntry.OnBehalf"/>: снятие
    /// по клапану идёт от имени автора клапана, О-109) — так цикл «логика применения открывает клапан → логика снятия
    /// накладывает тот же пресет» обрывает это правило, а не предохранитель глубины.
    /// </summary>
    /// <remarks>
    /// Без побочных эффектов: факт пропуска пишет механизм капсулы. Фактов, вызова и выбора видов (проходы пересчёта
    /// предикат не зовут, О-96) здесь нет. Ложная блокировка при совпавших id слотов разных пресетов (клонированные при
    /// импорте v1) — консервативна (О-96). Ядро однопоточно: операции не потокобезопасны.
    /// </remarks>
    internal static class ChainRules
    {
        /// <summary>
        /// Логика с автором <paramref name="author"/> на обращение вида <paramref name="kind"/> заблокирована
        /// </summary>
        /// <param name="ctx">Контекст расчёта</param>
        /// <param name="kind">Вид обращения; не проход пересчёта</param>
        /// <param name="author">Автор кандидата — носитель логики и слот</param>
        /// <exception cref="InvalidOperationException">Кадра нет; срабатывание без кадра-причины</exception>
        internal static bool IsBlocked(CalculationContext ctx, CallKind kind, in LogicAuthor author)
        {
            var frame = ctx.Current;
            if (frame == null)
                throw new InvalidOperationException($"Проверка цепочки «{kind}» вне кадра.");
            SourceChain chain;
            if (kind == CallKind.Trigger)
            {
                var cause = frame.Cause;
                if (cause == null)
                    throw new InvalidOperationException("Проверка цепочки срабатывания: у кадра нет кадра-причины.");
                chain = cause.Chain;
            }
            else
            {
                chain = frame.Chain;
            }

            var bySlot = kind == CallKind.Apply;
            if (bySlot ? chain.ContainsSlot(author.SlotId) : chain.Contains(author))
                return true;

            var stack = ctx.CallStack;
            for (var i = 0; i < stack.Count; i++)
            {
                var entry = stack[i];
                LogicAuthor onStack;
                if (entry.IsLogic)
                    onStack = entry.Author;
                else if (!entry.OnBehalf.IsNone)
                    onStack = entry.OnBehalf;
                else
                    continue;
                if (bySlot
                        ? string.Equals(onStack.SlotId, author.SlotId, StringComparison.Ordinal)
                        : onStack == author)
                    return true;
            }

            return false;
        }
    }
}
