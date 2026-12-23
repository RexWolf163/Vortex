using System.Collections.Generic;
using Vortex.BattleSystem.Examples.Battle.Model;
using Vortex.BattleSystem.Examples.Battle.Turns;
using Vortex.BattleSystem.Examples.TurnFlow.Model.Enums;

namespace Vortex.BattleSystem.Examples.TurnFlow.Model
{
    /// <summary>
    /// Состояние очереди ходов одной сессии: фаза хода, ключ хода, ходящая пешка, вид хода, признаки первой расстановки,
    /// принятой заявки конца и хода, восстановленного из сохранения, и пешки, ждущие новой расстановки отсчёта. Только
    /// данные: пишет только писатель состояния хода, событий и логики здесь нет.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Согласованность полей при допустимых аргументах выставляет писатель (допустимость проверяет вызывающий):
    /// <see cref="Mover"/> и <see cref="Key"/> пусты ⇔ фаза <see cref="TurnPhase.None"/>; вид хода задан ⇔ фаза «управление» или «конец»; в
    /// «управлении» вид — <see cref="TurnKind.Control"/>; признаки заявки и восстановленного хода бывают только в
    /// «управлении»; пока первой расстановки нет — фаза <see cref="TurnPhase.None"/>.</item>
    /// <item>Сторона ходящей пешки не хранится — она в записи индекса <see cref="Mover"/>.</item>
    /// <item>Один экземпляр на сессию: при сбросе писатель очищает его, а не пересоздаёт.</item>
    /// <item>Наружу данные хода отдаются только через текущий ход шины боя; модель закрыта от других сборок.</item>
    /// </list>
    /// </remarks>
    internal sealed class TurnFlowData
    {
        /// <summary>Пустое состояние: хода нет, первой расстановки не было</summary>
        internal TurnFlowData()
        {
        }

        /// <summary>Фаза хода</summary>
        internal TurnPhase Phase { get; set; } = TurnPhase.None;

        /// <summary>
        /// Ключ хода: новый на каждый ход и на ход, восстановленный из сохранения; null — хода нет. В снимок не входит
        /// </summary>
        internal TurnKey Key { get; set; }

        /// <summary>Запись основного индекса боя для ходящей пешки; null — хода нет</summary>
        internal BattlePawnEntry Mover { get; set; }

        /// <summary>
        /// Вид хода: задаётся по итогу волны начала хода; в фазах «нет хода» и «начало» —
        /// <see cref="TurnKind.None"/>
        /// </summary>
        internal TurnKind Kind { get; set; } = TurnKind.None;

        /// <summary>Первая расстановка отсчётов в этом бою сделана; входит в снимок</summary>
        internal bool IsCountdownSet { get; set; }

        /// <summary>
        /// Заявка конца хода принята и ждёт ближайшего простоя и кадра; повторная заявка отклоняется. В снимок не
        /// входит: после загрузки исполнитель решает заново
        /// </summary>
        internal bool IsEndRequested { get; set; }

        /// <summary>
        /// Ход в «управлении» восстановлен из сохранения, и событие начала хода по нему ещё не поднято. В снимок не
        /// входит
        /// </summary>
        internal bool IsResumePending { get; set; }

        /// <summary>
        /// Оживлённые пешки, ждущие новой расстановки отсчёта на ближайшем простое и кадре; без повторов. Добавляет
        /// обработчик оживления, снимает шаг очереди при постановке волны расстановки, очищают сбросы. Входит в снимок
        /// номерами записей — отметка переживает сохранение
        /// </summary>
        internal List<BattlePawnEntry> PendingCountdownSet { get; } = new();
    }
}
