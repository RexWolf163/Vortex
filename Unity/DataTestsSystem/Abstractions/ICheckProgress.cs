namespace Vortex.Unity.DataTestsSystem.Abstractions
{
    /// <summary>
    /// Канал прогресса прогона, который контроллер передаёт проверке.
    /// </summary>
    public interface ICheckProgress
    {
        /// <summary>
        /// Сообщить текущий шаг. Возвращает <c>true</c>, если пользователь отменил прогон:
        /// проверка должна прекратить работу и бросить <see cref="System.OperationCanceledException"/>.
        /// </summary>
        /// <param name="info">Что сейчас обрабатывается (обычно путь файла).</param>
        /// <param name="progress">Доля выполненного, 0..1.</param>
        bool Report(string info, float progress);
    }
}
