using System;

namespace Vortex.Core.ConditionsLogic.Model
{
    /// <summary>
    /// Группа, которая ставит подписки условий при проверке (<see cref="ConditionsGroup.Check"/>): какие именно —
    /// определяет схема наследника. Снимает подписки владелец — <see cref="DisposeListeners"/>, когда группа
    /// больше не отслеживается.
    /// </summary>
    [Serializable]
    public abstract class ReactiveConditionsGroup : ConditionsGroup
    {
        /// <summary>Снятие подписок всех условий группы</summary>
        public void DisposeListeners()
        {
            var conditions = Conditions;
            for (var i = 0; i < conditions.Count; i++)
                conditions[i].DisposeListeners();
        }

        /// <summary>
        /// Подписка всех условий группы независимо от схемы — для владельца, которому нужно отследить изменение
        /// любого условия (например, снятие уже выполненного). Перед подпиской каждого условия его прежние
        /// подписки снимаются.
        /// </summary>
        public void InitAllListeners()
        {
            var conditions = Conditions;
            for (var i = 0; i < conditions.Count; i++)
            {
                conditions[i].DisposeListeners();
                conditions[i].InitListeners();
            }
        }
    }
}
