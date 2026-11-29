using Vortex.Unity.DataTestsSystem.Config;
using Vortex.Unity.DataTestsSystem.Models;

namespace Vortex.Unity.DataTestsSystem.Abstractions
{
    /// <summary>
    /// Контракт проверки данных. Реализации находятся контроллером через <c>TypeCache</c>,
    /// поэтому нужен открытый конструктор без параметров.
    /// </summary>
    /// <remarks>
    /// Проверка не хранит состояния между прогонами: всё, что она нашла, возвращается в <see cref="CheckReport"/>.
    /// </remarks>
    public interface IDataCheck
    {
        /// <summary>Уникальный Id проверки; ключ отчёта в контроллере.</summary>
        string Id { get; }

        /// <summary>Название для меню и окна.</summary>
        string Title { get; }

        /// <summary>
        /// Выполнить проверку синхронно.
        /// </summary>
        /// <param name="settings">Общие настройки проверок (исключённые папки).</param>
        /// <param name="progress">Канал прогресса и отмены.</param>
        /// <exception cref="System.OperationCanceledException">Пользователь отменил прогон.</exception>
        CheckReport Run(DataTestsSettings settings, ICheckProgress progress);
    }
}
