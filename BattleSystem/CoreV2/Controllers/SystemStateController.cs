using System;
using Vortex.BattleSystem.CoreV2.Model;
using Vortex.BattleSystem.CoreV2.Model.Enums;

namespace Vortex.BattleSystem.CoreV2.Controllers
{
    /// <summary>
    /// Операции записи режима системы и признака паузы внешним владельцем (игровой контроллер, бой, система паузы).
    /// Единственная точка записи <see cref="SystemState"/> из других сборок; модель — немая (событий нет).
    /// </summary>
    /// <remarks>
    /// Режим Бой публичными операциями не пишется (переход с Боем на любой стороне — исключение, О-96): переход
    /// Idle ↔ Бой ведёт операция границы боя
    /// (<see cref="BattleBoundaryController"/>) внутренней операцией границы (<see cref="SetBattleBoundaryMode"/>) —
    /// вход и выход из боя обращаются к баффам в режиме Бой. Допустимости обращений здесь нет — она в
    /// <see cref="CallModeRules"/>. Контекст расчёта снимает режим и паузу при создании: смена режима этими операциями
    /// посреди действия расчёт не задевает (режим действия меняет только граница боя). Ядро однопоточно: операции не
    /// потокобезопасны.
    /// </remarks>
    public static class SystemStateController
    {
        /// <summary>
        /// Записать режим системы вне боя: Загрузка, Сохранение, Idle. Режим Бой пишет только граница боя
        /// (<see cref="SetBattleBoundaryMode"/>): переход с Боем на любой стороне, включая Бой → Бой, — исключение
        /// (О-96 Б8-10)
        /// </summary>
        /// <param name="state">Режим системы владельца</param>
        /// <param name="mode">Новый режим</param>
        /// <remarks>
        /// Сохранение и загрузка посреди боя — шов Battle v2.
        /// </remarks>
        /// <exception cref="ArgumentOutOfRangeException">Неизвестный режим</exception>
        /// <exception cref="InvalidOperationException">Текущий или новый режим — Бой: переход с Боем — только операцией
        /// границы боя</exception>
        public static void SetMode(this SystemState state, SystemMode mode)
        {
            if (!CallModeRules.IsKnownMode(mode))
                throw new ArgumentOutOfRangeException(nameof(mode), mode, "Неизвестный режим системы.");
            var current = state.Mode;
            if (current == SystemMode.Battle || mode == SystemMode.Battle)
                throw new InvalidOperationException(
                    $"Переход «{current}» → «{mode}»: режим Бой пишет только операция границы боя (вход или выход " +
                    "из боя).");
            state.Mode = mode;
        }

        /// <summary>
        /// Записать режим системы на границе боя: только Idle → Бой или Бой → Idle. Зовёт только операция границы боя
        /// (<see cref="BattleBoundaryController"/>) — единственный путь перехода, который не выполняет
        /// <see cref="SetMode"/>
        /// </summary>
        /// <param name="state">Режим системы владельца</param>
        /// <param name="mode">Новый режим</param>
        /// <exception cref="InvalidOperationException">Переход — не Idle ↔ Бой</exception>
        internal static void SetBattleBoundaryMode(this SystemState state, SystemMode mode)
        {
            var current = state.Mode;
            if (!IsBattleBoundaryTransition(current, mode))
                throw new InvalidOperationException(
                    $"Граница боя: переход «{current}» → «{mode}» недопустим — только Idle ↔ Бой.");
            state.Mode = mode;
        }

        /// <summary>
        /// Записать признак паузы
        /// </summary>
        /// <param name="state">Режим системы владельца</param>
        /// <param name="paused">Пауза</param>
        public static void SetPaused(this SystemState state, bool paused) => state.Paused = paused;

        /// <summary>
        /// Переход границы боя: Idle → Бой или Бой → Idle — требование <see cref="SetBattleBoundaryMode"/>
        /// </summary>
        /// <param name="current">Текущий режим</param>
        /// <param name="mode">Новый режим</param>
        private static bool IsBattleBoundaryTransition(SystemMode current, SystemMode mode) =>
            (current == SystemMode.Idle && mode == SystemMode.Battle) ||
            (current == SystemMode.Battle && mode == SystemMode.Idle);
    }
}
