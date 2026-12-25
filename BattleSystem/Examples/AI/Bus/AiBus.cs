using Vortex.Core.Extensions.ReactiveValues;

namespace Vortex.BattleSystem.Examples.AI.Bus
{
    /// <summary>
    /// Вход в ИИ пешек для показа боя: замок ожидания, которым показ просит ИИ не действовать, пока он не закончит.
    /// </summary>
    public static class AiBus
    {
        /// <summary>
        /// Замок ожидания: пока его держит хоть один держатель, ИИ не применяет решение и не завершает ход. Думать он
        /// продолжает
        /// </summary>
        /// <remarks>
        /// <list type="bullet">
        /// <item>Держатель берёт и отпускает замок сам за себя и обязан отпустить его при выключении: брошенный замок
        /// останавливает бой.</item>
        /// <item>Уже запущенную способность замок не останавливает.</item>
        /// <item>На новую сессию замок создаётся заново: прежние держатели и подписчики не переходят.</item>
        /// </list>
        /// </remarks>
        public static MultiLock WaitLock { get; private set; } = new();

        /// <summary>Новая сессия: замок без держателей и подписчиков</summary>
        internal static void Reset() => WaitLock = new MultiLock();
    }
}
