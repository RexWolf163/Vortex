using System.Collections.Generic;
using Vortex.BattleSystem.Examples.Battle.Model;
using Vortex.BattleSystem.Examples.Battle.Turns;
using Vortex.BattleSystem.Examples.TurnFlow.Model;
using Vortex.BattleSystem.Examples.TurnFlow.Model.Enums;

namespace Vortex.BattleSystem.Examples.TurnFlow.Controllers
{
    /// <summary>
    /// Писатель состояния очереди ходов — единственный, кто меняет <see cref="TurnFlowData"/>: переходы хода, признаки,
    /// отметки и сбросы. Проверок, лога и событий здесь нет: допустимость перехода проверяет вызывающий.
    /// </summary>
    /// <remarks>
    /// Составные операции пишут все поля хода (фаза, ходящая, вид, признаки заявки и восстановленного хода), фазу —
    /// последней; ключ — в начале, восстановлении и закрытии хода. При допустимых аргументах набор согласован: ходящая и
    /// ключ пусты ⇔ фаза «нет хода»; вид
    /// задан ⇔ «управление» или «конец»; в «управлении» вид — управление; заявка и восстановленный ход бывают только в
    /// «управлении». Допустимость аргументов проверяет вызывающий.
    /// </remarks>
    internal static class TurnFlowDataController
    {
        /// <summary>Полный сброс: хода нет, первой расстановки не было, признаков и отметок нет</summary>
        /// <param name="data">Состояние очереди ходов</param>
        internal static void SetOff(this TurnFlowData data)
        {
            data.IsCountdownSet = false;
            data.PendingCountdownSet.Clear();
            data.SetNoTurn();
        }

        /// <summary>
        /// Выход боя из «боя»: хода нет, признак восстановленного хода и отметки сняты; признак первой расстановки
        /// остаётся. Отметки снимаются, потому что вернуться в «бой» без выхода из «выключен» нельзя
        /// </summary>
        /// <param name="data">Состояние очереди ходов</param>
        internal static void SetLeftBattle(this TurnFlowData data)
        {
            data.PendingCountdownSet.Clear();
            data.SetNoTurn();
        }

        /// <summary>
        /// Восстановление из сохранения: сначала полный сброс, затем признак расстановки и отметки; есть ходящая — ход
        /// в «управлении», и событие начала по нему ещё не поднято. Загруженное не исправляется — согласованность и
        /// повторы проверяет разбор строки
        /// </summary>
        /// <param name="data">Состояние очереди ходов</param>
        /// <param name="isCountdownSet">Первая расстановка сделана</param>
        /// <param name="mover">Запись ходящей пешки; null — хода нет</param>
        /// <param name="pending">Записи пешек, ждущих новой расстановки отсчёта</param>
        internal static void SetRestored(this TurnFlowData data, bool isCountdownSet, BattlePawnEntry mover,
            IReadOnlyList<BattlePawnEntry> pending)
        {
            data.SetOff();
            data.IsCountdownSet = isCountdownSet;
            for (var i = 0; i < pending.Count; i++)
                data.PendingCountdownSet.Add(pending[i]);
            if (mover == null)
                return;
            data.Key = new TurnKey();
            data.Mover = mover;
            data.Kind = TurnKind.Control;
            data.IsEndRequested = false;
            data.IsResumePending = true;
            data.Phase = TurnPhase.Control;
        }

        /// <summary>Первая расстановка отсчётов в этом бою сделана</summary>
        /// <param name="data">Состояние очереди ходов</param>
        internal static void MarkCountdownSet(this TurnFlowData data) => data.IsCountdownSet = true;

        /// <summary>Отметить пешку к новой расстановке отсчёта; повтор проверяет вызывающий</summary>
        /// <param name="data">Состояние очереди ходов</param>
        /// <param name="entry">Запись оживлённой пешки</param>
        internal static void AddPendingCountdownSet(this TurnFlowData data, BattlePawnEntry entry) =>
            data.PendingCountdownSet.Add(entry);

        /// <summary>
        /// Снять все отметки к расстановке. Вызывающий снимает их при постановке волны «расстановка отсчёта», после
        /// копирования её целей, а не по её завершении: оживление во время волны добавит новую отметку, и она не должна
        /// пропасть
        /// </summary>
        /// <param name="data">Состояние очереди ходов</param>
        internal static void ClearPendingCountdownSet(this TurnFlowData data) => data.PendingCountdownSet.Clear();

        /// <summary>
        /// Начало хода: новый ключ, ходящая выбрана, вида ещё нет, заявки и восстановленного хода нет
        /// </summary>
        /// <param name="data">Состояние очереди ходов</param>
        /// <param name="mover">Запись ходящей пешки</param>
        internal static void SetTurnStarted(this TurnFlowData data, BattlePawnEntry mover)
        {
            data.Key = new TurnKey();
            data.Mover = mover;
            data.Kind = TurnKind.None;
            data.IsEndRequested = false;
            data.IsResumePending = false;
            data.Phase = TurnPhase.Start;
        }

        /// <summary>Ход в «управлении»: вид — управление</summary>
        /// <param name="data">Состояние очереди ходов</param>
        internal static void SetControl(this TurnFlowData data)
        {
            data.Kind = TurnKind.Control;
            data.IsEndRequested = false;
            data.IsResumePending = false;
            data.Phase = TurnPhase.Control;
        }

        /// <summary>Пропуск хода: вид — пропуск, сразу «конец»</summary>
        /// <param name="data">Состояние очереди ходов</param>
        internal static void SetSkip(this TurnFlowData data)
        {
            data.Kind = TurnKind.Skip;
            data.IsEndRequested = false;
            data.IsResumePending = false;
            data.Phase = TurnPhase.End;
        }

        /// <summary>Заявка конца хода принята</summary>
        /// <param name="data">Состояние очереди ходов</param>
        internal static void SetEndRequested(this TurnFlowData data) => data.IsEndRequested = true;

        /// <summary>
        /// Ход из «управления» уходит в «конец» (принятая заявка, гибель или изгнание ходящей): вид и ходящая
        /// остаются — текущий ход ещё показывает закончившую пешку
        /// </summary>
        /// <param name="data">Состояние очереди ходов</param>
        internal static void SetTurnEnding(this TurnFlowData data)
        {
            data.IsEndRequested = false;
            data.IsResumePending = false;
            data.Phase = TurnPhase.End;
        }

        /// <summary>Событие начала по восстановленному ходу поднято</summary>
        /// <param name="data">Состояние очереди ходов</param>
        internal static void ClearResumePending(this TurnFlowData data) => data.IsResumePending = false;

        /// <summary>Хода нет: ключ, ходящая, вид и признаки заявки и восстановленного хода сняты</summary>
        /// <param name="data">Состояние очереди ходов</param>
        internal static void SetNoTurn(this TurnFlowData data)
        {
            data.Key = null;
            data.Mover = null;
            data.Kind = TurnKind.None;
            data.IsEndRequested = false;
            data.IsResumePending = false;
            data.Phase = TurnPhase.None;
        }
    }
}
