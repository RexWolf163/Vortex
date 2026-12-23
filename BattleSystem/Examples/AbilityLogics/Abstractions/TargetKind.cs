using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.Unity.EditorTools.Attributes;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Abstractions
{
    /// <summary>
    /// Стратегия вида цели: кто подходит логике способности и какой состав получается при сделанном выборе. Лежит в
    /// слоте логики удара, лечения или баффа; вызывает её только контроллер целей пакета.
    /// </summary>
    /// <remarks>
    /// Требования к наследнику:
    /// <list type="bullet">
    /// <item>свой атрибут <c>[Serializable]</c> (не наследуется) и конструктор без параметров; под IL2CPP —
    /// <c>[Preserve]</c>; перенос и переименование — только с <c>[MovedFrom]</c>, иначе слот опустеет;</item>
    /// <item>без изменяемого состояния: один экземпляр обслуживает все бои;</item>
    /// <item>ответ — только из входа: ни шин, ни индекса боя вид не читает, кость сам не бросает. О живости спрашивает
    /// пешку (<see cref="Pawn.Controllers.PawnPositionController.IsDead"/>);</item>
    /// <item>без ключа импорта и без вложенных полей <c>[SerializeReference]</c>: одинаковые виды одной способности
    /// проверка сверяет по сериализованным настройкам.</item>
    /// </list>
    /// Тождество вида — точный тип класса, а не ссылка: у каждой логики в слоте свой экземпляр.
    /// </remarks>
    [Serializable, HideReferenceObjectPicker, ClassLabel("$KindTitle")]
    public abstract partial class TargetKind
    {
        /// <summary>Конструктор наследника</summary>
        protected TargetKind()
        {
        }

        /// <summary>
        /// Описание вида с текущей настройкой; читается при каждой отрисовке инспектора — дешёвое и без исключений
        /// </summary>
        public abstract string Description { get; }

        /// <summary>
        /// Кто определяет состав целей. Способ <see cref="TargetChoice.Random"/> объявляет только наследник
        /// <see cref="RandomTargetKind"/>: у остальных выбирать случаю нечем, и состав способности такой вид отвергнет
        /// </summary>
        public abstract TargetChoice Choice { get; }

        /// <summary>Кого вид может задеть; пустой набор — ошибка настройки</summary>
        public abstract TargetZones Zones { get; }

        /// <summary>
        /// Вид отдаёт и павших. Ответ обязан совпадать с отбором в <see cref="GetAllowed"/> и <see cref="Resolve"/>: по
        /// нему самопроверка судит, есть ли кого поднимать воскрешению
        /// </summary>
        public abstract bool AllowsDead { get; }

        /// <summary>Допустимые пешки: все, кто может оказаться целью, пока выбор не сделан</summary>
        /// <param name="query">Герой и стороны боя</param>
        /// <returns>Пешки без пустых и повторов; никто не подходит — пустой список</returns>
        protected internal abstract IReadOnlyList<ExamplePawn> GetAllowed(in TargetQuery query);

        /// <summary>
        /// Состав целей при сделанном выборе. У случайного вида это все, среди кого выберет случай: в бою он возьмёт
        /// часть, проба бьёт всех
        /// </summary>
        /// <param name="query">Герой и стороны боя</param>
        /// <param name="selected">Цели, которые выбрал игрок, — по всем видам способности</param>
        /// <returns>Пешки без пустых и повторов; никто не подходит — пустой список</returns>
        protected internal abstract IReadOnlyList<ExamplePawn> Resolve(in TargetQuery query,
            IReadOnlyList<ExamplePawn> selected);

        /// <summary>
        /// Тот же вид цели: точный тип совпал, настройка не важна. Этим же типом подписаны строки
        /// <see cref="TargetsByKind"/>
        /// </summary>
        /// <param name="other">Другой вид; null — не тот же</param>
        internal bool IsSameKind(TargetKind other) => other != null && other.GetType() == GetType();

        /// <summary>Тип годится как тождество вида: не абстрактный наследник <see cref="TargetKind"/></summary>
        /// <param name="type">Тип, не null</param>
        internal static bool IsConcreteKind(Type type) =>
            !type.IsAbstract && typeof(TargetKind).IsAssignableFrom(type);
    }
}
