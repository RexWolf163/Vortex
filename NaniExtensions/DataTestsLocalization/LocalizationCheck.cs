using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Naninovel;
using Naninovel.ManagedText;
using UnityEditor;
using Vortex.Unity.DataTestsSystem.Abstractions;
using Vortex.Unity.DataTestsSystem.Config;
using Vortex.Unity.DataTestsSystem.Controllers;
using Vortex.Unity.DataTestsSystem.Models;
using Vortex.Unity.DataTestsSystem.Views;

namespace Vortex.NaniExtensions.DataTestsLocalization
{
    /// <summary>
    /// Проверка локализации Naninovel и Vortex-ассета локализации.
    /// </summary>
    /// <remarks>
    /// Эталон каждого документа локали строится так же, как его генерирует окно Localization Naninovel:
    /// <see cref="ManagedTextLocalizer"/> для документов Managed Text, <see cref="ScriptLocalizer"/> для сценариев
    /// реестра. Соответствие перевода исходнику — наличие ключа в исходнике: у реплик сценария ключ —
    /// сама фраза (её id — хэш текста), у документов Managed Text (<c>Gallery.txt</c> и т.п.) — ключ в исходном
    /// файле. С эталоном сравнивается документ в каждой папке локали:
    /// <list type="bullet">
    /// <item>«Документ устарел» — строка «; исходник» над переводом есть и не совпадает с текущим текстом
    /// (нужно перегенерировать документы локализации); отсутствие этой строки нарушением не считается;</item>
    /// <item>«id ≠ хэш текста» — у volatile-id (<c>~…</c>) хэш исходного текста из комментария не равен id;</item>
    /// <item>«Нет перевода» — ключа нет, значение пустое или нет всего документа;</item>
    /// <item>«Документ без оригинала», «Ключ без оригинала» — в локали есть то, чего нет в исходниках;</item>
    /// <item>разметка, кодировка, кириллица, совпадение с исходником — <see cref="TranslationRules"/>;</item>
    /// <item>структура — папки локалей против языков конфигурации и <c>Locales</c>, шапка документа; дубли ключей.</item>
    /// </list>
    /// Vortex-ассет — <see cref="VortexAssetPass"/>. Пути — из конфигурации Naninovel (<see cref="NaniLocalizationPaths"/>).
    /// Каждая запись каждой локали без проблем даёт находку «OK».
    /// </remarks>
    public sealed class LocalizationCheck : IDataCheck
    {
        public const string CheckId = "nani-localization";

        public string Id => CheckId;

        public string Title => "Localization";

        public CheckReport Run(DataTestsSettings settings, ICheckProgress progress)
        {
            var paths = NaniLocalizationPaths.Resolve();
            var sink = new LocalizationFindings();
            var counters = new Counters { Exclusions = LocalizationCheckSettings.instance.Snapshot() };

            var locales = CollectLocales(paths, settings);
            var sources = CollectManagedTextSources(paths, settings);
            var scripts = CollectScripts(sink);
            var total = Math.Max(1, sources.Count + scripts.Count);
            var step = 0;

            CheckLocaleFolders(paths, locales, sources, sink);

            foreach (var (documentPath, assetPath) in sources)
            {
                if (progress.Report(assetPath, (float)step++ / total))
                    throw new OperationCanceledException();
                CheckManagedTextSource(paths, settings, locales, documentPath, assetPath, sink, counters);
            }

            foreach (var (scriptPath, script, assetPath) in scripts)
            {
                if (progress.Report(assetPath, (float)step++ / total))
                    throw new OperationCanceledException();
                CheckScript(paths, settings, locales, scriptPath, script, assetPath, sink, counters);
            }

            var sourcePaths = new HashSet<string>(sources.Select(s => s.documentPath), StringComparer.Ordinal);
            var scriptPaths = new HashSet<string>(scripts.Select(s => s.scriptPath), StringComparer.Ordinal);
            foreach (var locale in locales)
                CheckOrphanDocuments(paths, settings, locale, sourcePaths, scriptPaths, sink);

            VortexAssetPass.Run(sink, paths.DefaultLocale);

            return new CheckReport(CheckId, Title, DateTime.Now, LocalizationCategories.All, sink.Findings,
                counters.Scanned, counters.Skipped);
        }

        [MenuItem(DataTestsMenu.Root + "Localization", false, DataTestsMenu.ChecksPriority + 10)]
        private static void RunFromMenu() => DataTestsMenu.RunAndShow<LocalizationCheck>();

        /// <summary>Состояние прогона: счётчики файлов и исключения настроек.</summary>
        private sealed class Counters
        {
            public int Scanned;
            public int Skipped;
            public IdenticalExclusions Exclusions;
        }

        #region Сбор

        private static List<string> CollectLocales(NaniLocalizationPaths paths, DataTestsSettings settings)
        {
            var result = new List<string>();
            foreach (var dir in Directory.GetDirectories(paths.L10nRoot))
            {
                var path = dir.Replace('\\', '/');
                if (!ProjectFiles.IsExcluded(path + "/", settings))
                    result.Add(Path.GetFileName(path));
            }

            result.Sort(StringComparer.Ordinal);
            return result;
        }

        private static List<(string documentPath, string assetPath)> CollectManagedTextSources(
            NaniLocalizationPaths paths, DataTestsSettings settings)
        {
            var result = new List<(string, string)>();
            foreach (var file in Directory.EnumerateFiles(paths.TextRoot, "*.txt", SearchOption.AllDirectories))
            {
                var assetPath = file.Replace('\\', '/');
                if (ProjectFiles.IsExcluded(assetPath, settings))
                    continue;
                var relative = assetPath.Substring(paths.TextRoot.Length + 1);
                result.Add((relative.Substring(0, relative.Length - ".txt".Length), assetPath));
            }

            result.Sort((a, b) => string.Compare(a.Item1, b.Item1, StringComparison.Ordinal));
            return result;
        }

        /// <summary>Сценарии реестра ресурсов Naninovel; запись без ассета — «Не разобрано».</summary>
        private static List<(string scriptPath, Script script, string assetPath)> CollectScripts(
            LocalizationFindings sink)
        {
            var prefix = Configuration.GetOrDefault<ScriptsConfiguration>().Loader.PathPrefix;
            var resources = EditorResources.LoadOrDefault();
            var resourcesPath = AssetDatabase.GetAssetPath(resources);

            var result = new List<(string, Script, string)>();
            foreach (var record in resources.GetAllRecords(prefix).OrderBy(r => r.Key, StringComparer.Ordinal))
            {
                var path = record.Key.StartsWith(prefix + "/", StringComparison.Ordinal)
                    ? record.Key.Substring(prefix.Length + 1)
                    : record.Key;
                var assetPath = AssetDatabase.GUIDToAssetPath(record.Value);
                var script = string.IsNullOrEmpty(assetPath) ? null : AssetDatabase.LoadAssetAtPath<Script>(assetPath);
                if (script == null)
                {
                    sink.Add(new FindingLocation(resourcesPath, 0, "EditorResources", path), record.Value, null,
                        LocalizationCategories.Unparsed, "запись реестра сценариев без ассета");
                    continue;
                }

                result.Add((path, script, assetPath));
            }

            return result;
        }

        #endregion

        #region Структура

        private static void CheckLocaleFolders(NaniLocalizationPaths paths, List<string> locales,
            List<(string documentPath, string assetPath)> sources, LocalizationFindings sink)
        {
            HashSet<string> localesDocument = null;
            var localesSource = sources.FirstOrDefault(s => s.documentPath == ManagedTextPaths.Locales);
            if (localesSource.assetPath != null)
            {
                var doc = LocalizationDocument.Load(localesSource.assetPath, false);
                if (doc.Parsed != null)
                    localesDocument = new HashSet<string>(doc.Parsed.Records.Select(r => r.Key), StringComparer.Ordinal);
            }

            foreach (var locale in locales)
            {
                var location = new FindingLocation($"{paths.L10nRoot}/{locale}", 0, locale, "folder", locale);
                if (locale == paths.SourceLocale)
                    sink.Add(location, locale, null, LocalizationCategories.Structure,
                        "папка исходной локали: исходный текст берётся из сценариев и исходных документов");
                if (!paths.ConfigLanguages.Contains(locale))
                    sink.Add(location, locale, null, LocalizationCategories.Structure,
                        "тега нет в языках конфигурации локализации Naninovel");
                if (localesDocument != null && !localesDocument.Contains(locale))
                    sink.Add(location, locale, localesSource.assetPath, LocalizationCategories.Structure,
                        $"тега нет в документе {ManagedTextPaths.Locales}");
            }
        }

        private static void CheckOrphanDocuments(NaniLocalizationPaths paths, DataTestsSettings settings,
            string locale, HashSet<string> sourcePaths, HashSet<string> scriptPaths, LocalizationFindings sink)
        {
            var textRoot = $"{paths.L10nRoot}/{locale}/{paths.TextPrefix}";
            if (!Directory.Exists(textRoot))
                return;

            var scriptsRoot = paths.LocaleScriptsRoot(locale) + "/";
            foreach (var file in Directory.EnumerateFiles(textRoot, "*.txt", SearchOption.AllDirectories))
            {
                var assetPath = file.Replace('\\', '/');
                if (ProjectFiles.IsExcluded(assetPath, settings))
                    continue;

                var isScript = assetPath.StartsWith(scriptsRoot, StringComparison.Ordinal);
                var relative = isScript
                    ? assetPath.Substring(scriptsRoot.Length)
                    : assetPath.Substring(textRoot.Length + 1);
                relative = relative.Substring(0, relative.Length - ".txt".Length);

                if (isScript ? scriptPaths.Contains(relative) : sourcePaths.Contains(relative))
                    continue;

                sink.Add(new FindingLocation(assetPath, 0, locale, string.Empty, locale), relative, null,
                    LocalizationCategories.OrphanDocument,
                    isScript ? "нет сценария с таким путём в реестре" : "нет исходного документа Managed Text");
            }
        }

        #endregion

        #region Документы

        private static void CheckManagedTextSource(NaniLocalizationPaths paths, DataTestsSettings settings,
            List<string> locales, string documentPath, string assetPath, LocalizationFindings sink, Counters counters)
        {
            counters.Scanned++;
            var multiline = paths.ManagedText.IsMultilineDocument(documentPath);
            var source = LocalizationDocument.Load(assetPath, multiline);
            AddDuplicates(source, paths.SourceLocale, sink);
            AddControlCharacters(source, paths.SourceLocale, sink);
            if (source.Parsed == null)
            {
                sink.Add(new FindingLocation(assetPath, 0, paths.SourceLocale, string.Empty, paths.SourceLocale),
                    null, null, LocalizationCategories.Unparsed, source.ParseError);
                return;
            }

            foreach (var record in source.Parsed.Records)
                AddSourceEscapes(assetPath, paths.SourceLocale, record.Key, source.LineOf(record.Key), record.Value,
                    sink);

            var localizer = new ManagedTextLocalizer(new ManagedTextLocalizer.Options
            {
                Annotate = true,
                AnnotationPrefix = paths.AnnotationPrefix
            });
            var expected = localizer.Localize(source.Parsed);

            foreach (var locale in locales)
                if (locale != paths.SourceLocale)
                    CheckLocaleDocument(paths, settings, locale, paths.LocaleTextPath(locale, documentPath), multiline,
                        expected, assetPath, sink, counters);
        }

        private static void CheckScript(NaniLocalizationPaths paths, DataTestsSettings settings, List<string> locales,
            string scriptPath, Script script, string assetPath, LocalizationFindings sink, Counters counters)
        {
            counters.Scanned++;
            ManagedTextDocument expected;
            try
            {
                var localizer = new ScriptLocalizer(new ScriptLocalizer.Options
                {
                    Annotate = true,
                    AnnotationPrefix = paths.AnnotationPrefix,
                    Separator = paths.Separator
                });
                expected = localizer.Localize(script);
            }
            catch (Exception e)
            {
                sink.Add(new FindingLocation(assetPath, 0, paths.SourceLocale, scriptPath, paths.SourceLocale), null,
                    null, LocalizationCategories.Unparsed, $"не удалось построить эталон сценария: {e.Message}");
                return;
            }

            foreach (var record in expected.Records)
                AddSourceEscapes(assetPath, paths.SourceLocale, record.Key, 0,
                    LocalizationDocument.SourcePart(record.Comment, paths.AnnotationPrefix), sink);

            foreach (var locale in locales)
                if (locale != paths.SourceLocale)
                    CheckLocaleDocument(paths, settings, locale, paths.LocaleScriptPath(locale, scriptPath), true,
                        expected, assetPath, sink, counters);
        }

        private static void CheckLocaleDocument(NaniLocalizationPaths paths, DataTestsSettings settings,
            string locale, string documentAssetPath, bool multiline, ManagedTextDocument expected,
            string sourceAssetPath, LocalizationFindings sink, Counters counters)
        {
            if (ProjectFiles.IsExcluded(documentAssetPath, settings))
            {
                counters.Skipped++;
                return;
            }

            if (!File.Exists(documentAssetPath))
            {
                foreach (var record in expected.Records)
                    sink.Add(new FindingLocation(documentAssetPath, 0, locale, record.Key, locale),
                        LocalizationDocument.SourcePart(record.Comment, paths.AnnotationPrefix), sourceAssetPath,
                        LocalizationCategories.Missing, "нет документа перевода");
                return;
            }

            counters.Scanned++;
            var doc = LocalizationDocument.Load(documentAssetPath, multiline);

            if (doc.HeaderTarget != null && (doc.HeaderTarget != locale || doc.HeaderSource != paths.SourceLocale))
                sink.Add(new FindingLocation(documentAssetPath, 0, locale, "header", locale, 1),
                    $"<{doc.HeaderSource}> → <{doc.HeaderTarget}>", sourceAssetPath, LocalizationCategories.Structure,
                    $"шапка документа «<{doc.HeaderSource}> to <{doc.HeaderTarget}>», ожидается " +
                    $"«<{paths.SourceLocale}> to <{locale}>»");

            AddDuplicates(doc, locale, sink);
            AddControlCharacters(doc, locale, sink);
            if (doc.Parsed == null)
            {
                sink.Add(new FindingLocation(documentAssetPath, 0, locale, string.Empty, locale), null,
                    sourceAssetPath, LocalizationCategories.Unparsed, doc.ParseError);
                return;
            }

            var expectedKeys = new HashSet<string>(StringComparer.Ordinal);
            foreach (var record in expected.Records)
            {
                expectedKeys.Add(record.Key);
                var location = new FindingLocation(documentAssetPath, 0, locale, record.Key, locale,
                    doc.LineOf(record.Key));
                var source = LocalizationDocument.SourcePart(record.Comment, paths.AnnotationPrefix);

                if (!doc.Parsed.TryGet(record.Key, out var existing) || string.IsNullOrWhiteSpace(existing.Value))
                {
                    sink.Add(location, source, sourceAssetPath, LocalizationCategories.Missing,
                        "ключа нет в документе или перевод пустой");
                    continue;
                }

                var issues = 0;
                var documentSource = LocalizationDocument.SourcePart(existing.Comment, paths.AnnotationPrefix);
                // Соответствие перевода исходнику — наличие ключа в исходнике (выше). Строка «; исходник» над
                // переводом не обязательна; если она есть и расходится с текущим текстом — документ устарел.
                if (documentSource.Length > 0 && documentSource != source)
                {
                    sink.Add(location, existing.Value, sourceAssetPath, LocalizationCategories.StaleDocument,
                        $"исходник сейчас «{source}», в документе «{documentSource}»");
                    issues++;
                }

                if (CheckIdHash(paths, record.Key, documentSource, out var hashDetails))
                {
                    sink.Add(location, existing.Value, sourceAssetPath, LocalizationCategories.IdHash, hashDetails);
                    issues++;
                }

                var identicalAllowed = counters.Exclusions.IsAllowed(locale, record.Key);
                foreach (var (category, details) in TranslationRules.Check(paths.SourceLocale, locale, source,
                             existing.Value, identicalAllowed))
                {
                    sink.Add(location, existing.Value, sourceAssetPath, category, details);
                    issues++;
                }

                if (issues == 0)
                    sink.AddOk(location, existing.Value, sourceAssetPath);
            }

            foreach (var record in doc.Parsed.Records)
            {
                if (expectedKeys.Contains(record.Key))
                    continue;

                var location = new FindingLocation(documentAssetPath, 0, locale, record.Key, locale,
                    doc.LineOf(record.Key));
                sink.Add(location, record.Value, sourceAssetPath, LocalizationCategories.OrphanKey,
                    "ключа нет в исходнике: запись осталась от прежнего текста или удалённой реплики");

                var documentSource = LocalizationDocument.SourcePart(record.Comment, paths.AnnotationPrefix);
                if (CheckIdHash(paths, record.Key, documentSource, out var hashDetails))
                    sink.Add(location, record.Value, sourceAssetPath, LocalizationCategories.IdHash, hashDetails);
            }
        }

        /// <summary>
        /// Volatile-id (<c>~…</c>) — хэш текста реплики (<see cref="CryptoUtils.PersistentHexCode"/>). True —
        /// хотя бы один id ключа не совпал с хэшем своего текста из комментария.
        /// </summary>
        private static bool CheckIdHash(NaniLocalizationPaths paths, string key, string sourceText, out string details)
        {
            details = null;
            if (key.IndexOf('~') < 0 || string.IsNullOrEmpty(sourceText))
                return false;

            var ids = key.Split(paths.Separator);
            var texts = sourceText.Split(paths.Separator);
            if (ids.Length != texts.Length)
                return false;

            var mismatches = new List<string>();
            for (var i = 0; i < ids.Length; i++)
            {
                if (!ids[i].StartsWith("~", StringComparison.Ordinal))
                    continue;
                var expected = "~" + CryptoUtils.PersistentHexCode(texts[i]);
                if (expected != ids[i])
                    mismatches.Add($"{ids[i]} → по тексту {expected}");
            }

            if (mismatches.Count == 0)
                return false;
            details = $"id не соответствует тексту комментария: {string.Join(", ", mismatches)}";
            return true;
        }

        /// <summary>Битый escape в исходном тексте записи — «Разметка» на исходном документе.</summary>
        private static void AddSourceEscapes(string sourceAssetPath, string sourceLocale, string key, int line,
            string text, LocalizationFindings sink)
        {
            var details = TranslationRules.CheckSource(text ?? string.Empty);
            if (details != null)
                sink.Add(new FindingLocation(sourceAssetPath, 0, sourceLocale, key, sourceLocale, line), text, null,
                    LocalizationCategories.Markup, details);
        }

        /// <summary>Строки с управляющими символами (NUL и т. п.) — «Кодировка» на строке файла.</summary>
        private static void AddControlCharacters(LocalizationDocument doc, string locale, LocalizationFindings sink)
        {
            foreach (var (key, line, symbols) in doc.ControlCharacters)
                sink.Add(new FindingLocation(doc.AssetPath, 0, locale, key, locale, line), null, null,
                    LocalizationCategories.Encoding, $"управляющие символы в строке {line}: {symbols}");
        }

        private static void AddDuplicates(LocalizationDocument doc, string locale, LocalizationFindings sink)
        {
            foreach (var (key, line) in doc.Duplicates)
                sink.Add(new FindingLocation(doc.AssetPath, 0, locale, key, locale, line), key, null,
                    LocalizationCategories.DuplicateKey, $"ключ повторяется (первое вхождение — строка {doc.LineOf(key)})");
        }

        #endregion
    }
}
