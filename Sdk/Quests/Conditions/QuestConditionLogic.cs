using System;
using Sirenix.OdinInspector;
using Vortex.Unity.ConditionsLogic.Model;

namespace Vortex.Sdk.Quests.Conditions
{
    /// <summary>
    /// Уровень абстракции квестовых условий. Логика проверки и подписок — <see cref="Vortex.Core.ConditionsLogic.Model.ConditionLogic"/>,
    /// подпись в инспекторе — <see cref="UnityConditionLogic"/>.
    ///
    /// Контракт реактивности (INV-7): любое пробуждение перепроверки обязано проходить через
    /// <c>QuestController.CheckQuestStartConditions()</c> — прямым <c>+=</c> или через
    /// <c>QuestController.SetListener</c>. И старт, и прерывание перечитываются из этой единой точки;
    /// условие, будящее иной символ, выпадет из interrupt-логики (квест не заблокируется/не разблокируется).
    ///
    /// Пример подписки:
    /// <code>
    /// public override void InitListeners()
    /// {
    ///     ExampleEngine.OnStart += QuestController.CheckQuestStartConditions;
    ///     // Альтернативная подписка для IReactiveData:
    ///     // QuestController.SetListener(GameController.Instance, this);
    /// }
    /// </code>
    /// </summary>
    [Serializable, HideReferenceObjectPicker]
    public abstract class QuestConditionLogic : UnityConditionLogic
    {
    }
}
