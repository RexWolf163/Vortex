namespace Vortex.Core.System.Enums
{
    /// <summary>Где остановилась инициализация драйвера системы в текущем домене.</summary>
    public enum DriverInitState
    {
        /// <summary>Система драйвер не принимала: подключение не запускалось.</summary>
        NotStarted = 0,

        /// <summary>Подключение запущено и не завершилось: подключение или инициализация драйвера бросили исключение.</summary>
        Started = 1,

        /// <summary>Подключение и инициализация драйвера завершились без исключения.</summary>
        Completed = 2
    }
}
