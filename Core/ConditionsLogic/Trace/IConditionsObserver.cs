namespace Vortex.Core.ConditionsLogic.Trace
{
    /// <summary>
    /// Наблюдатель проверки дерева условий: получает вход в узел (индекс среди соседей) и результат узла.
    /// Вызовы строго парные и вложенные: Enter(i) … [вложенные пары] … Exit(result).
    /// </summary>
    public interface IConditionsObserver
    {
        /// <summary>Вход в узел с индексом среди соседей</summary>
        void Enter(int index);

        /// <summary>Выход из узла, вошедшего последним, с его результатом</summary>
        void Exit(bool result);
    }
}
