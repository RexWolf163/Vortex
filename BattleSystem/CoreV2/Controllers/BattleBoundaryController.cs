using System;
using System.Collections.Generic;
using Vortex.BattleSystem.CoreV2.Abstractions;
using Vortex.BattleSystem.CoreV2.Model;
using Vortex.BattleSystem.CoreV2.Model.Enums;

namespace Vortex.BattleSystem.CoreV2.Controllers
{
    /// <summary>
    /// Переход Idle ↔ Бой (ТЗ 2.6, 1.2 «Поведение вне боя»; отклонения О-83, О-85, О-86, О-96): смена режима системы и
    /// режима действия контекста внутренними операциями границы, опрос входа или выхода, пересчёт после. Единственный
    /// путь перехода Idle ↔ Бой и единственный писатель режима Бой: <see cref="SystemStateController.SetMode"/> переход
    /// с Боем на любой стороне не выполняет (исключение, О-96 Б8-10).
    /// </summary>
    /// <remarks>
    /// Порядок писателей режима: сначала режим системы (<see cref="SystemStateController.SetBattleBoundaryMode"/> —
    /// проверяет переход), затем режим действия контекста
    /// (<see cref="CalculationContextController.SetBattleBoundaryMode"/>). Контекст создаёт владелец до перехода
    /// (<see cref="CalculationContextController.Create"/>, ТЗ 1.1) с тем же режимом системы. Операции держат на стеке
    /// вызовов запись вызова владельца (без логики, <c>default</c>-капсула) всё время своей работы: любое исключение
    /// внутри оставляет контекст испорченным (<see cref="CalculationContext.IsCorrupted"/>, отклонение О-35) — его и
    /// нейтральные копии выбрасывают. Исключения предпроверок бросаются до записи вызова владельца и контекст не
    /// портят. Отката через <c>try/finally</c> нет: при полупереходе (исключение после
    /// переключения) <see cref="SystemState"/> остаётся в новом режиме. Переход через промежуточные режимы (Загрузка,
    /// Сохранение) в обход границы невозможен: режим Бой пишет только граница (О-96 Б8-10); сохранение и загрузка
    /// посреди боя — шов Battle v2. Сигналов нет: кадры и факты перехода владелец
    /// забирает сам после действия (И-О1). Ядро однопоточно: операции не потокобезопасны (О-56).
    /// <para>Не входит: создание контекста; решения поведения вне боя (обнуление, фиксация, индикация, применение
    /// модификаторов — шаги правил баффов в их капсуле); ход расчёта кадра (<see cref="CalculationRunController"/>,
    /// <see cref="FrameCycle"/>); пересчёт участника (<see cref="RecalcPass"/>).</para>
    /// </remarks>
    public static class BattleBoundaryController
    {
        /// <summary>
        /// Войти в бой: режим системы, затем режим действия контекста Idle → Бой; опрос входа
        /// (<see cref="CallKind.BattleEnter"/>) — капсулы опрашиваемых носителей логик участников
        /// (<see cref="ICalculationParticipant.CollectPolled"/>) по порядку, каждая — свой корневой кадр (индицированные
        /// баффы выполняют разовые эффекты применения, О-62); затем пересчёт участников (в бою — действующие и не
        /// отключённые носители)
        /// </summary>
        /// <param name="ctx">Контекст расчёта действия; чистый, вне вызова; режим действия равен режиму системы</param>
        /// <param name="state">Режим системы владельца; режим — Idle</param>
        /// <param name="participants">Модели участников боя; обход <c>for</c>, не хранятся</param>
        /// <remarks>
        /// Зовёт владелец боя (Battle v2) вне вызова. Держит запись вызова владельца на стеке всё время операции (см.
        /// класс); исключение в опросе или пересчёте оставляет режим системы и режим действия в Бою. Кадр опроса:
        /// источник — участник, целей нет (О-97 В3). После возврата
        /// владелец находит: режим системы и режим действия контекста — Бой; корневые кадры входа в конце дерева, факты —
        /// в отчёте; производные участников пересчитаны; контекст снова чист. Повторный вход из логики или капсулы —
        /// исключение; повторный вход в бой — исключение (режим уже Бой).
        /// </remarks>
        /// <exception cref="ArgumentNullException">Режим системы, список участников или его элемент — null</exception>
        /// <exception cref="InvalidOperationException">Режим действия контекста не равен режиму системы; режим системы
        /// — не Idle; контекст испорчен (О-35); стек вызовов не пуст</exception>
        public static void EnterBattle(this CalculationContext ctx, SystemState state,
            IReadOnlyList<object> participants)
        {
            RequireBoundary(ctx, state, participants, SystemMode.Idle, "Вход в бой");

            var owner = new CallEntry(CallKind.BattleEnter, default, null);
            ctx.PushCall(owner);
            state.SetBattleBoundaryMode(SystemMode.Battle);
            ctx.SetBattleBoundaryMode(SystemMode.Battle);
            for (var i = 0; i < participants.Count; i++)
                CalculationRunController.PollParticipant(ctx, CallKind.BattleEnter, participants[i], 0);
            for (var i = 0; i < participants.Count; i++)
                RecalcPass.Run(ctx, participants[i], false, null);
            ctx.PopCall(owner);
        }

        /// <summary>
        /// Выйти из боя: опрос выхода (<see cref="CallKind.BattleExit"/>) в режиме Бой — капсулы опрашиваемых носителей
        /// логик участников (<see cref="ICalculationParticipant.CollectPolled"/>, на выходе — и отключённые, О-93) по
        /// порядку, каждая — свой корневой кадр (обнуление и индикация — снятие правилами баффов, не клапаном: вложенный
        /// вызов снятия <see cref="CalculationRunController.Call"/> (ветка от правил) с видом
        /// <see cref="CallKind.Remove"/>, логики снятия выполняются, у отключённых — нет, ТЗ 2.5; О-54, О-62, О-93); затем пересчёт «вне боя»
        /// (участвуют только носители с модификаторами вне боя, ТЗ 2.3 п.5); затем режим системы, затем режим действия
        /// контекста Бой → Idle
        /// </summary>
        /// <param name="ctx">Контекст расчёта действия; чистый, вне вызова; режим действия равен режиму системы</param>
        /// <param name="state">Режим системы владельца; режим — Бой</param>
        /// <param name="participants">Модели участников боя; обход <c>for</c>, не хранятся</param>
        /// <remarks>
        /// Зовёт владелец боя (Battle v2) вне вызова. Держит запись вызова владельца на стеке всё время операции (см.
        /// класс); исключение в опросе или пересчёте оставляет режим системы и режим действия в Бою (переключение —
        /// последним шагом). После возврата владелец находит: режим системы и режим действия контекста — Idle; корневые
        /// кадры выхода в конце дерева, факты — в отчёте; производные участников пересчитаны «вне боя»; контекст снова
        /// чист. Изменения кадров опроса выхода считаются по правилам боя, на момент кадра; итоговый пересчёт «вне боя»
        /// кадров не пишет — владелец читает текущие значения модели. Повторный вход из логики или капсулы —
        /// исключение; повторный выход — исключение (режим уже Idle).
        /// </remarks>
        /// <exception cref="ArgumentNullException">Режим системы, список участников или его элемент — null</exception>
        /// <exception cref="InvalidOperationException">Режим действия контекста не равен режиму системы; режим системы
        /// — не Бой; контекст испорчен (О-35); стек вызовов не пуст</exception>
        public static void ExitBattle(this CalculationContext ctx, SystemState state,
            IReadOnlyList<object> participants)
        {
            RequireBoundary(ctx, state, participants, SystemMode.Battle, "Выход из боя");

            var owner = new CallEntry(CallKind.BattleExit, default, null);
            ctx.PushCall(owner);
            for (var i = 0; i < participants.Count; i++)
                CalculationRunController.PollParticipant(ctx, CallKind.BattleExit, participants[i], 0);
            for (var i = 0; i < participants.Count; i++)
                RecalcPass.Run(ctx, participants[i], true, null);
            state.SetBattleBoundaryMode(SystemMode.Idle);
            ctx.SetBattleBoundaryMode(SystemMode.Idle);
            ctx.PopCall(owner);
        }

        /// <summary>
        /// Предпроверки границы до записи вызова владельца: аргументы, ворота «стек пуст», контекст чист, режим
        /// действия равен режиму системы, режим системы — ожидаемый
        /// </summary>
        private static void RequireBoundary(CalculationContext ctx, SystemState state,
            IReadOnlyList<object> participants, SystemMode expected, string operation)
        {
            if (state == null)
                throw new ArgumentNullException(nameof(state));
            CalculationRunController.RequireParticipants(participants);
            CalculationRunController.RequireEmptyStack(ctx, operation);
            ctx.RequireClean();
            if (ctx.Mode != state.Mode)
                throw new InvalidOperationException(
                    $"{operation}: режим действия контекста «{ctx.Mode}» не равен режиму системы «{state.Mode}».");
            if (state.Mode != expected)
                throw new InvalidOperationException(
                    $"{operation}: режим системы «{state.Mode}», ожидался «{expected}».");
        }
    }
}
