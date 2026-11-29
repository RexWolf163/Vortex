namespace Vortex.Unity.NetworkSystem.Drivers
{
    /// <summary>
    /// Этап жизни одной попытки в транспорте — от создания до освобождения ресурсов.
    /// Общий словарь для реализаций <c>INetworkAttempt</c> в драйверах пакета; потребителю сети не нужен.
    /// </summary>
    public enum AttemptState
    {
        /// <summary>Создана: подготовлена, в транспорт ещё не отправлена.</summary>
        Created = 0,

        /// <summary>Идёт: отправлена, результата ещё нет.</summary>
        Running = 1,

        /// <summary>Готова: результат есть.</summary>
        Done = 2,

        /// <summary>
        /// Освобождена: ресурсы транспорта и временные файлы отпущены; полученный результат остаётся доступен.
        /// </summary>
        Disposed = 3
    }
}
