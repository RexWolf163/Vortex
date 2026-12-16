using System;
using Sirenix.OdinInspector;
using Vortex.Unity.ConditionsLogic.Model;

namespace Vortex.Sdk.Quests.Conditions
{
    /// <summary>
    /// Группа условий квеста — уровень абстракции квестов над <see cref="LazyAndConditions"/>: TRUE, когда
    /// выполнены ВСЕ её условия (ленивое AND без возврата, см. <see cref="Vortex.Core.ConditionsLogic.Model.LazyAndGroup"/>).
    ///
    /// AND здесь осознан — он даёт <b>атомарное детерминированное отслеживание</b>: проверка подписывает ровно
    /// первое невыполненное условие («блокер»), а остальные проверяет только когда оно откроется (перепроверка
    /// каскадом сдвигает подписку к следующему блокеру).
    ///
    /// НЕ менять на OR: OR-группа стала бы истинной при открытии ЛЮБОГО из условий, значит пришлось бы
    /// подписываться на ВСЕ условия невыполненной группы (однозначного блокера нет) — это ломает атомарное
    /// отслеживание. Группировка (имя группы) — организационная, не логический OR; дерево условий вычисляется
    /// как плоское AND. OR/NOT/XOR внутри группы — через <see cref="LogicGateCondition"/>. Подробнее — README,
    /// раздел «Реактивная перепроверка условий».
    ///
    /// В группу кладутся условия, соблюдающие контракт INV-7 (<see cref="QuestConditionLogic"/>).
    /// </summary>
    [Serializable, HideReferenceObjectPicker]
    public class QuestConditions : LazyAndConditions
    {
    }
}
