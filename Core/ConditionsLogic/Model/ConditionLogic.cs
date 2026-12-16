using System;

namespace Vortex.Core.ConditionsLogic.Model
{
    /// <summary>
    /// Атомарное проверяемое условие: отвечает «выполнено ли сейчас» и умеет ставить/снимать подписки на
    /// изменения данных, от которых зависит ответ.
    ///
    /// Кого будят подписки — решает наследник (доменный уровень): пакет условий не знает, кто и как
    /// перепроверяет. Например, квестовые условия будят перепроверку квестов (контракт уровня квестов).
    ///
    /// Контракт подписок: <see cref="DisposeListeners"/> без подписок — no-op. Схемы свёртки (группы) перед
    /// подпиской условия снимают его прежние подписки.
    /// </summary>
    [Serializable]
    public abstract class ConditionLogic
    {
        /// <summary>Выполнено ли условие сейчас. Синхронно, без побочных эффектов</summary>
        public abstract bool Check();

        /// <summary>Подписка на изменения данных, от которых зависит <see cref="Check"/></summary>
        public abstract void InitListeners();

        /// <summary>Снятие подписок, поставленных <see cref="InitListeners"/></summary>
        public abstract void DisposeListeners();
    }
}
