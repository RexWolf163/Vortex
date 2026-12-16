using System;
using System.Collections.Generic;

namespace Vortex.Core.ConditionsLogic.Model
{
    /// <summary>
    /// Группа условий, которую владелец (квест, переключатель, витрина) сворачивает в один ответ «выполнено ли».
    /// Схема свёртки и политика подписок — у наследника. Где хранятся условия — тоже у наследника
    /// (сериализуемая оболочка платформенного слоя или любой список в чистом C#).
    ///
    /// Группа — контейнер верхнего уровня у владельца; составное условие внутри дерева — гейт, который сам
    /// является <see cref="ConditionLogic"/>.
    /// </summary>
    [Serializable]
    public abstract class ConditionsGroup
    {
        /// <summary>Условия группы в порядке проверки</summary>
        public abstract IReadOnlyList<ConditionLogic> Conditions { get; }

        /// <summary>Выполнена ли группа сейчас</summary>
        public abstract bool Check();
    }
}
