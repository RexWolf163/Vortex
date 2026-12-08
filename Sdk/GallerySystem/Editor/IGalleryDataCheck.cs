using System.Collections.Generic;
using Vortex.Unity.DataTestsSystem.Abstractions;
using Vortex.Unity.DataTestsSystem.Config;
using Vortex.Unity.DataTestsSystem.Models;

namespace Vortex.Sdk.GallerySystem.Editor
{
    /// <summary>
    /// Дополнительная проверка в тесте DataTests «Gallery»: её находки выводятся в общий отчёт галереи. Через неё
    /// пакеты и инструменты проекта, которые создают или ведут карточки галереи (например, фабрика катсцен),
    /// добавляют свои проверки, а пакет галереи о них не знает.
    /// </summary>
    /// <remarks>
    /// Реализации находятся через <c>TypeCache</c>; нужен открытый конструктор без параметров. Порядок запуска —
    /// по полному имени типа. Исключение из <see cref="Run"/> прерывает весь тест «Gallery».
    /// </remarks>
    public interface IGalleryDataCheck
    {
        /// <summary>Название проверки для полосы прогресса.</summary>
        string Title { get; }

        /// <summary>
        /// Категории находок проверки. Id не совпадают с категориями теста «Gallery» и других дополнительных
        /// проверок: повтор Id — исключение при сборке отчёта.
        /// </summary>
        IReadOnlyList<FindingCategory> Categories { get; }

        /// <summary>
        /// Проверить и добавить находки в <paramref name="findings"/> — по одной на проверенное значение, включая
        /// «OK». Только чтение. Отмена в <paramref name="progress"/> — <see cref="System.OperationCanceledException"/>.
        /// </summary>
        /// <returns>Число проверенных объектов: прибавляется к счётчику проверенных файлов отчёта.</returns>
        int Run(DataTestsSettings settings, ICheckProgress progress, List<CheckFinding> findings);
    }
}
