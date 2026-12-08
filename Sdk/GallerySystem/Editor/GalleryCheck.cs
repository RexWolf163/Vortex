using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using Vortex.Sdk.GallerySystem.View;
using Vortex.Unity.DataTestsSystem.Abstractions;
using Vortex.Unity.DataTestsSystem.Config;
using Vortex.Unity.DataTestsSystem.Controllers;
using Vortex.Unity.DataTestsSystem.Models;
using Vortex.Unity.DataTestsSystem.Views;

namespace Vortex.Sdk.GallerySystem.Editor
{
    /// <summary>
    /// Тест галереи. Свои проверки — имена карточек: имя записи — идентификатор карточки (метки «открыта»,
    /// исключения, подмены превью, выделение), поэтому оно не пустое и уникально среди всех пресетов карточек
    /// проекта, всех видов вместе. Затем — дополнительные проверки <see cref="IGalleryDataCheck"/> из других сборок,
    /// их находки идут в тот же отчёт.
    /// </summary>
    /// <remarks>
    /// Проверяются все ассеты-пресеты, чья запись реализует <see cref="IGalleryCard"/> (кроме исключённых папок), не
    /// только загружаемые базой. Имена сравниваются посимвольно, как их сравнивают метки. Исправления нет: какое из
    /// повторяющихся имён менять, решает разработчик (переименование теряет метки, поставленные на прежнее имя).
    /// </remarks>
    public sealed class GalleryCheck : IDataCheck
    {
        public const string CheckId = "gallery";

        private const string CategoryOk = "ok";
        private const string CategoryDuplicate = "duplicate-name";
        private const string CategoryEmpty = "empty-name";
        private const string NameField = "nameRecord";

        private static readonly FindingCategory[] Categories =
        {
            new(CategoryOk, "OK", FindingSeverity.Ok),
            new(CategoryDuplicate, "Дубль имени", FindingSeverity.Error),
            new(CategoryEmpty, "Пустое имя", FindingSeverity.Error),
        };

        public string Id => CheckId;

        public string Title => "Gallery";

        public CheckReport Run(DataTestsSettings settings, ICheckProgress progress)
        {
            var findings = new List<CheckFinding>();
            var categories = new List<FindingCategory>(Categories);
            var scanned = CheckNames(settings, progress, findings);

            foreach (var check in FindExtraChecks())
            {
                if (progress.Report(check.Title, 0f))
                    throw new OperationCanceledException();

                categories.AddRange(check.Categories);
                scanned += check.Run(settings, progress, findings);
            }

            return new CheckReport(CheckId, Title, DateTime.Now, categories, findings, scanned, 0);
        }

        private static int CheckNames(DataTestsSettings settings, ICheckProgress progress, List<CheckFinding> findings)
        {
            if (progress.Report("Пресеты карточек галереи", 0f))
                throw new OperationCanceledException();

            var cards = GalleryCardPresets.FindAll(path => ProjectFiles.IsExcluded(path, settings));
            var byName = cards.Where(c => !string.IsNullOrWhiteSpace(c.Name))
                .GroupBy(c => c.Name, StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => g.Select(c => c.Path).ToList(), StringComparer.Ordinal);

            for (var i = 0; i < cards.Count; i++)
            {
                var card = cards[i];
                if (progress.Report(card.Path, (float)i / cards.Count))
                    throw new OperationCanceledException();

                var typeName = card.PresetType.Name;
                var location = new FindingLocation(card.Path, 0, $"{typeName} «{card.Name}»", NameField, typeName);
                if (string.IsNullOrWhiteSpace(card.Name))
                {
                    findings.Add(new CheckFinding(location, card.Name, null, CategoryEmpty,
                        "имя записи пустое — карточку не открыть меткой и не выбрать в галерее"));
                    continue;
                }

                var paths = byName[card.Name];
                if (paths.Count > 1)
                {
                    var others = paths.Where(p => p != card.Path).ToList();
                    findings.Add(new CheckFinding(location, card.Name, others[0], CategoryDuplicate,
                        $"то же имя у {others.Count} карточ(ек): {string.Join(", ", others.Take(5))}" +
                        $"{(others.Count > 5 ? ", …" : string.Empty)} — метки и выбор в галерее их не различат; " +
                        "переименовать одну (метки на прежнем имени потеряются)"));
                    continue;
                }

                findings.Add(new CheckFinding(location, card.Name, null, CategoryOk));
            }

            return cards.Count;
        }

        private static IEnumerable<IGalleryDataCheck> FindExtraChecks() =>
            TypeCache.GetTypesDerivedFrom<IGalleryDataCheck>()
                .Where(type => !type.IsAbstract && !type.IsInterface && !type.ContainsGenericParameters)
                .OrderBy(type => type.FullName, StringComparer.Ordinal)
                .Select(type => (IGalleryDataCheck)Activator.CreateInstance(type))
                .ToList();

        [MenuItem(DataTestsMenu.Root + "Gallery", false, DataTestsMenu.ChecksPriority + 31)]
        private static void RunFromMenu() => DataTestsMenu.RunAndShow<GalleryCheck>();
    }
}
