using System.Collections.Generic;
using Vortex.Unity.DataTestsSystem.Models;

namespace Vortex.Unity.DataTestsSystem.Abstractions
{
    /// <summary>
    /// Проверка, умеющая исправлять находки отдельных категорий. У заголовка такой категории в окне отчёта —
    /// кнопка «Исправить»; после исправления контроллер перезапускает проверку.
    /// </summary>
    public interface IFixableCheck : IDataCheck
    {
        /// <summary>Находки категории исправляются этой проверкой.</summary>
        bool CanFix(string categoryId);

        /// <summary>Что сделает исправление — текст диалога подтверждения.</summary>
        string DescribeFix(string categoryId);

        /// <summary>
        /// Исправить находки категории синхронно.
        /// </summary>
        /// <param name="categoryId">Категория, для которой <see cref="CanFix"/> вернул true.</param>
        /// <param name="findings">Находки к исправлению — без подтверждённых отклонений.</param>
        /// <param name="ignored">Подтверждённые отклонения этой категории: их исправлять нельзя.</param>
        /// <param name="progress">Канал прогресса и отмены.</param>
        /// <returns>Итог для лога.</returns>
        /// <exception cref="System.OperationCanceledException">Пользователь отменил исправление.</exception>
        string Fix(string categoryId, IReadOnlyList<CheckFinding> findings, IReadOnlyList<CheckFinding> ignored,
            ICheckProgress progress);
    }
}
