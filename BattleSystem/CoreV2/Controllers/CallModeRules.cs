using System;
using Vortex.BattleSystem.CoreV2.Model.Enums;

namespace Vortex.BattleSystem.CoreV2.Controllers
{
    /// <summary>
    /// Таблица «режим × вид обращения» (ТЗ 1.1, И-Р8; отклонение О-48): допустимость вида обращения в режиме системы с
    /// учётом паузы. Чистые функции на <c>switch</c>. Единственное место запрета отложенных вызовов и срабатываний в
    /// Idle, правил «режим известен» (<see cref="IsKnownMode"/>), «режим действий» (применение, снятие, update,
    /// изменение набора владельцем — <see cref="IsOwnerSetChangeAllowed"/>) и «вне боя по режиму»
    /// (<see cref="IsOutOfBattle"/>).
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Сохранение — ни одного вида;</item>
    /// <item>Загрузка — только проходы пересчёта;</item>
    /// <item>Бой — все виды; вход в бой и выход из боя — только в Бою, только из операции границы боя
    /// (<see cref="BattleBoundaryController"/>):
    /// режим Бой ставится до входа, Idle — после выхода;</item>
    /// <item>Idle — применение, снятие, update, такт Idle (не при паузе), пересчёт; без моментов хода и круга, без
    /// trigger и отложенных вызовов.</item>
    /// </list>
    /// Пауза останавливает только такт Idle, не расчёт кадра боя. Проход пересчёта распознаёт предикат матрицы
    /// (<see cref="CallWriteMatrix.IsRecalcPass"/>). Матрицы записи и записи режима здесь нет. Ядро однопоточно:
    /// операции не потокобезопасны.
    /// </remarks>
    public static class CallModeRules
    {
        /// <summary>
        /// Вид обращения допустим в режиме
        /// </summary>
        /// <param name="mode">Режим системы</param>
        /// <param name="paused">Пауза</param>
        /// <param name="kind">Вид обращения</param>
        /// <exception cref="ArgumentOutOfRangeException">Неизвестный режим или вид</exception>
        public static bool IsAllowed(SystemMode mode, bool paused, CallKind kind)
        {
            if (!IsKnownMode(mode))
                throw new ArgumentOutOfRangeException(nameof(mode), mode, "Неизвестный режим системы.");
            if (CallWriteMatrix.IsRecalcPass(kind))
                return mode != SystemMode.Saving;
            return kind switch
            {
                CallKind.Apply or CallKind.Remove or CallKind.Update => IsActionMode(mode),
                CallKind.TurnStart or CallKind.TurnEnd or CallKind.RoundStart or CallKind.RoundEnd =>
                    mode == SystemMode.Battle,
                CallKind.BattleEnter or CallKind.BattleExit => mode == SystemMode.Battle,
                CallKind.IdleTick => mode == SystemMode.Idle && !paused,
                CallKind.Trigger => mode == SystemMode.Battle,
                _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Неизвестный вид обращения.")
            };
        }

        /// <summary>
        /// Режим известен: значение перечисления от Загрузки до Idle. Единственное место правила: его зовут таблица
        /// «режим × вид» (<see cref="IsAllowed"/>) и смена режима системы (<see cref="SystemStateController.SetMode"/>)
        /// </summary>
        /// <param name="mode">Режим системы</param>
        public static bool IsKnownMode(SystemMode mode) => mode >= SystemMode.Loading && mode <= SystemMode.Idle;

        /// <summary>
        /// Изменение набора баффов владельцем допустимо в режиме: в тех же режимах, что применение и снятие, — Бой и
        /// Idle (О-96 Б8-8; в Загрузке и Сохранении — нет). Зовут правила носителей в операциях владельца над набором,
        /// которые не идут через таблицу «режим × вид» (для баффа — отключение и включение экземпляра)
        /// </summary>
        /// <param name="mode">Режим действия контекста</param>
        public static bool IsOwnerSetChangeAllowed(SystemMode mode) => IsActionMode(mode);

        /// <summary>
        /// Режим действий: Бой или Idle — режимы, в которых допустимы применение, снятие, update и изменение набора
        /// владельцем. Единственное место правила: его зовут строка таблицы (<see cref="IsAllowed"/>) и
        /// <see cref="IsOwnerSetChangeAllowed"/>
        /// </summary>
        private static bool IsActionMode(SystemMode mode) => mode == SystemMode.Battle || mode == SystemMode.Idle;

        /// <summary>
        /// Вид обращения допустим в режиме; иначе — исключение. Зовут владелец расчёта (ТЗ 2.1 п.1) и операции ядра
        /// </summary>
        /// <param name="mode">Режим системы</param>
        /// <param name="paused">Пауза</param>
        /// <param name="kind">Вид обращения</param>
        /// <exception cref="InvalidOperationException">Вид недопустим в режиме (И-Р8)</exception>
        /// <exception cref="ArgumentOutOfRangeException">Неизвестный режим или вид</exception>
        public static void Require(SystemMode mode, bool paused, CallKind kind)
        {
            if (!IsAllowed(mode, paused, kind))
                throw new InvalidOperationException(
                    $"Обращение «{kind}» недопустимо в режиме «{mode}»{(paused ? " (пауза)" : string.Empty)} (И-Р8).");
        }

        /// <summary>
        /// Вне боя по режиму: режим действия — не Бой (Idle, Загрузка — О-96 Б8-9). Единственное место правила: его
        /// зовут пересчёт участников (закрытие кадра, <see cref="CalculationRunController.Recalculate"/>, немедленная
        /// ветка <see cref="CalculationRunController.RequestRecalc"/>) и правила носителей (отложенное применение
        /// индикации баффа). Выход из боя передаёт признак «вне боя» пересчёту явно: режим действия там ещё Бой (О-46)
        /// </summary>
        /// <param name="mode">Режим действия контекста</param>
        public static bool IsOutOfBattle(SystemMode mode) => mode != SystemMode.Battle;
    }
}
