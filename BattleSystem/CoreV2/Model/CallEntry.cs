using Vortex.BattleSystem.CoreV2.Abstractions;
using Vortex.BattleSystem.CoreV2.Logics;
using Vortex.BattleSystem.CoreV2.Model.Enums;

namespace Vortex.BattleSystem.CoreV2.Model
{
    /// <summary>
    /// Запись одного вызова в стеке вызовов контекста: вид обращения, капсула с носителем, id носителя логики и
    /// исполняемая логика слота. Вершина стека — текущий вызов: от неё операции контекста берут автора, капсулу и слот
    /// (подделать автора структурой логика не может). Запись вызова владельца — запись корневой операции ядра на всё
    /// время операции: без логики, капсула <c>default</c> (автор — «без автора»); она же — открывший вызов корневого
    /// кадра (<see cref="ReactionFrame"/>). Запись капсулы — с капсулой, без логики. Классификация записи — только
    /// предикатами <see cref="IsLogic"/>, <see cref="IsCapsule"/>, <see cref="IsOwner"/> (одно место правила; их зовут
    /// все узлы ядра, читающие стек). Кладут и снимают записи только операции ядра. Не сохраняется.
    /// </summary>
    internal readonly struct CallEntry
    {
        /// <summary>
        /// Запись вызова
        /// </summary>
        /// <param name="kind">Вид обращения</param>
        /// <param name="capsule">Капсула, привязанная к носителю, с id носителя логики. У записи логики — ссылка
        /// <c>self</c> механизма капсулы (при применении — id созданного или существующего экземпляра, индикация О-62;
        /// ссылку строят правила О5); у записи капсулы — как во входе (<see cref="CapsuleCall.CarrierId"/>:
        /// при применении на новом экземпляре — null, носитель — заявка правил носителя, О-89, О-95; у капсул со
        /// слот-логиками — непустой id); <c>default</c> — вызов владельца (запись корневой операции ядра)</param>
        /// <param name="logic">Исполняемая логика слота; у вызова владельца и у записи капсулы — null</param>
        /// <param name="onBehalf">Автор, от чьего имени идёт вызов капсулы по правилам (снятие по клапану — автор
        /// клапана, О-109); у прочих записей — <see cref="LogicAuthor.None"/></param>
        internal CallEntry(CallKind kind, CapsuleRef capsule, SlotLogic logic, LogicAuthor onBehalf = default)
        {
            Kind = kind;
            Capsule = capsule;
            Logic = logic;
            OnBehalf = onBehalf;
        }

        /// <summary>Вид обращения</summary>
        internal CallKind Kind { get; }

        /// <summary>
        /// Капсула, привязанная к носителю, с id носителя логики; <c>default</c> — вызов владельца (запись корневой
        /// операции ядра)
        /// </summary>
        internal CapsuleRef Capsule { get; }

        /// <summary>
        /// Id носителя логики — из ссылки на капсулу; у вызова владельца и у записи капсулы применения на новом
        /// экземпляре — null
        /// </summary>
        internal string CarrierId => Capsule.CarrierId;

        /// <summary>Исполняемая логика слота; у вызова владельца и у записи капсулы — null</summary>
        internal SlotLogic Logic { get; }

        /// <summary>
        /// Автор, от чьего имени правила вызвали капсулу (запись капсулы снятия по клапану — автор клапана, О-109);
        /// <see cref="LogicAuthor.None"/> — без автора. На классификацию записи не влияет; предикат цепочки учитывает его
        /// как автора на стеке (<c>ChainRules</c>)
        /// </summary>
        internal LogicAuthor OnBehalf { get; }

        /// <summary>Запись логики: исполняемая логика задана</summary>
        internal bool IsLogic => Logic != null;

        /// <summary>Запись капсулы: капсула задана, логики нет</summary>
        internal bool IsCapsule => Logic == null && Capsule.Capsule != null;

        /// <summary>Запись вызова владельца: ни логики, ни капсулы (<c>default</c>-капсула)</summary>
        internal bool IsOwner => Logic == null && Capsule.Capsule == null;

        /// <summary>
        /// Та же запись: вид, капсула (по ссылке), носитель (по ссылке), id носителя, логика (по ссылке) и автор «от
        /// имени» совпадают — сверка снимаемой записи с положенной
        /// </summary>
        /// <param name="other">Ожидаемая запись</param>
        internal bool Matches(in CallEntry other) =>
            Kind == other.Kind && ReferenceEquals(Logic, other.Logic) && OnBehalf == other.OnBehalf &&
            ReferenceEquals(Capsule.Capsule, other.Capsule.Capsule) &&
            Capsule.IsSameCarrier(other.Capsule.Bearer, other.CarrierId);

        /// <summary>
        /// Автор вызова: id носителя логики и id слота логики; у записи без логики (владельца, капсулы) —
        /// <see cref="LogicAuthor.None"/>
        /// </summary>
        /// <exception cref="System.ArgumentException">Логика есть, а id носителя или id слота пусты</exception>
        internal LogicAuthor Author => IsLogic ? new LogicAuthor(CarrierId, Logic.SlotId) : LogicAuthor.None;
    }
}
