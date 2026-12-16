namespace Vortex.Core.ConditionsLogic.Model
{
    /// <summary>
    /// Свёртка группы условий. Пустая группа выполнена в любом режиме: «нет условий — нет ограничений».
    /// </summary>
    public enum GroupMode
    {
        /// <summary>Выполнены все условия</summary>
        And,

        /// <summary>Выполнено хотя бы одно условие</summary>
        Or
    }
}
