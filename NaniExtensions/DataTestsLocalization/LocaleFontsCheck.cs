using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Naninovel;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using Vortex.Unity.DataTestsSystem.Abstractions;
using Vortex.Unity.DataTestsSystem.Config;
using Vortex.Unity.DataTestsSystem.Controllers;
using Vortex.Unity.DataTestsSystem.Models;
using Vortex.Unity.DataTestsSystem.Views;
using Vortex.Unity.DataTestsSystem.Yaml;

namespace Vortex.NaniExtensions.DataTestsLocalization
{
    /// <summary>
    /// Шрифты локалей: каждый TMP-шрифт, на который ссылаются префабы и сцены, вместе с цепочкой fallback'ов
    /// (своих и глобальных из TMP Settings) содержит все символы переводов каждой локали. Находка — пара
    /// «шрифт × локаль».
    /// </summary>
    /// <remarks>
    /// Переключения шрифта по языку нет — любой текст любой локали может попасть в любой шрифт UI, поэтому
    /// проверяются все пары; осознанно неподходящие (отладочная консоль и т. п.) закрываются подтверждёнными
    /// отклонениями. Наличие глифа считается как в билде: статический шрифт — только запечённые символы;
    /// динамический — запечённые (если атлас не очищается при сборке) или глиф в исходном файле шрифта
    /// (<c>m_SourceFontFile</c>). Тексты — значения документов локалей; исходная локаль — исходные документы
    /// Managed Text и реплики сценариев. Пробельные, управляющие и форматные символы не проверяются.
    /// </remarks>
    public sealed class LocaleFontsCheck : IDataCheck
    {
        public const string CheckId = "nani-locale-fonts";

        private const string CategoryOk = "ok";
        private const string CategoryMissing = "missing-glyphs";
        private const int ListLimit = 40;

        private static readonly string[] UsageExtensions = { ".prefab", ".unity" };

        private static readonly FindingCategory[] Categories =
        {
            new(CategoryOk, "OK", FindingSeverity.Ok),
            new(CategoryMissing, "Нет символов", FindingSeverity.Error),
        };

        public string Id => CheckId;

        public string Title => "Locale Fonts";

        /// <summary>Символ локали и первое место, где он встретился.</summary>
        private sealed class LocaleText
        {
            public readonly Dictionary<int, (string path, string key)> Characters = new();
        }

        public CheckReport Run(DataTestsSettings settings, ICheckProgress progress)
        {
            var fonts = CollectUsedFonts(settings, progress, out var scanned, out var skipped);
            var paths = NaniLocalizationPaths.Resolve();
            var locales = CollectLocaleTexts(paths, settings);
            var universe = new HashSet<int>();
            foreach (var text in locales.Values)
                universe.UnionWith(text.Characters.Keys);
            var coverage = new FontCoverage(universe);
            var findings = new List<CheckFinding>();

            var step = 0;
            foreach (var (fontPath, usage) in fonts.OrderBy(f => f.Key, StringComparer.Ordinal))
            {
                var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fontPath);
                if (progress.Report(fontPath, 0.5f + 0.5f * step++ / Math.Max(1, fonts.Count)))
                    throw new OperationCanceledException();
                if (font == null)
                    continue;

                var fontLabel = $"{font.name} ({usage.Count} комп.)";
                foreach (var (locale, text) in locales.OrderBy(l => l.Key, StringComparer.Ordinal))
                {
                    var missing = text.Characters.Keys.Where(c => !coverage.Supports(font, c))
                        .OrderBy(c => c).ToList();
                    var location = new FindingLocation(fontPath, 0, locale, fontLabel, locale);
                    findings.Add(missing.Count == 0
                        ? new CheckFinding(location, null, null, CategoryOk)
                        : new CheckFinding(location, Sample(missing), text.Characters[missing[0]].path,
                            CategoryMissing, Describe(missing, text, usage)));
                }
            }

            return new CheckReport(CheckId, Title, DateTime.Now, Categories, findings, scanned, skipped);
        }

        [MenuItem(DataTestsMenu.Root + "Locale Fonts", false, DataTestsMenu.ChecksPriority + 12)]
        private static void RunFromMenu() => DataTestsMenu.RunAndShow<LocaleFontsCheck>();

        #region Fonts in use

        /// <summary>Шрифты, на которые ссылаются TMP-компоненты (<c>m_fontAsset</c>), и где они используются.</summary>
        private static Dictionary<string, List<string>> CollectUsedFonts(DataTestsSettings settings,
            ICheckProgress progress, out int scanned, out int skipped)
        {
            var result = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            var resolver = new AssetGuidResolver();
            var files = ProjectFiles.Collect(UsageExtensions, settings);
            scanned = skipped = 0;
            for (var i = 0; i < files.Count; i++)
            {
                if (progress.Report(files[i], 0.5f * i / files.Count))
                    throw new OperationCanceledException();

                var text = File.ReadAllText(files[i]);
                if (!UnityYamlReader.IsTextYaml(text))
                {
                    skipped++;
                    continue;
                }

                scanned++;
                if (text.IndexOf("m_fontAsset", StringComparison.Ordinal) < 0)
                    continue;

                var references = new List<UnityYamlReference>();
                UnityYamlReader.Read(text, references);
                foreach (var reference in references)
                {
                    if (!reference.Path.EndsWith("m_fontAsset", StringComparison.Ordinal) ||
                        !resolver.TryResolve(reference.Guid, out var fontPath) ||
                        !fontPath.EndsWith(".asset", StringComparison.OrdinalIgnoreCase))
                        continue;
                    if (!result.TryGetValue(fontPath, out var usage))
                        result[fontPath] = usage = new List<string>();
                    usage.Add(files[i]);
                }
            }

            return result;
        }

        #endregion

        #region Locale texts

        private static Dictionary<string, LocaleText> CollectLocaleTexts(NaniLocalizationPaths paths,
            DataTestsSettings settings)
        {
            var result = new Dictionary<string, LocaleText>(StringComparer.Ordinal);

            // Исходная локаль: исходные документы Managed Text и реплики сценариев.
            var source = new LocaleText();
            result[paths.SourceLocale] = source;
            foreach (var file in Directory.EnumerateFiles(paths.TextRoot, "*.txt", SearchOption.AllDirectories))
            {
                var assetPath = file.Replace('\\', '/');
                if (ProjectFiles.IsExcluded(assetPath, settings))
                    continue;
                var documentPath = assetPath.Substring(paths.TextRoot.Length + 1);
                documentPath = documentPath.Substring(0, documentPath.Length - ".txt".Length);
                var doc = LocalizationDocument.Load(assetPath, paths.ManagedText.IsMultilineDocument(documentPath));
                if (doc.Parsed != null)
                    foreach (var record in doc.Parsed.Records)
                        AddText(source, record.Value, assetPath, record.Key);
            }

            var prefix = Configuration.GetOrDefault<ScriptsConfiguration>().Loader.PathPrefix;
            var localizer = new ScriptLocalizer(new ScriptLocalizer.Options
            {
                Annotate = false,
                Separator = paths.Separator
            });
            foreach (var record in EditorResources.LoadOrDefault().GetAllRecords(prefix))
            {
                var assetPath = AssetDatabase.GUIDToAssetPath(record.Value);
                var script = string.IsNullOrEmpty(assetPath) ? null : AssetDatabase.LoadAssetAtPath<Script>(assetPath);
                if (script == null || ProjectFiles.IsExcluded(assetPath, settings))
                    continue;
                try
                {
                    foreach (var line in localizer.Localize(script).Records)
                        AddText(source, line.Comment, assetPath, line.Key);
                }
                catch (Exception)
                {
                    // Сценарий, для которого Naninovel не строит документ, — забота проверки Localization.
                }
            }

            // Локали: значения всех документов папки локали.
            foreach (var dir in Directory.GetDirectories(paths.L10nRoot))
            {
                var locale = Path.GetFileName(dir);
                var root = $"{paths.L10nRoot}/{locale}/{paths.TextPrefix}";
                if (locale == paths.SourceLocale || !Directory.Exists(root) ||
                    ProjectFiles.IsExcluded(dir.Replace('\\', '/') + "/", settings))
                    continue;

                var text = new LocaleText();
                result[locale] = text;
                var scriptsRoot = paths.LocaleScriptsRoot(locale) + "/";
                foreach (var file in Directory.EnumerateFiles(root, "*.txt", SearchOption.AllDirectories))
                {
                    var assetPath = file.Replace('\\', '/');
                    if (ProjectFiles.IsExcluded(assetPath, settings))
                        continue;
                    var relative = assetPath.Substring(root.Length + 1);
                    relative = relative.Substring(0, relative.Length - ".txt".Length);
                    var multiline = assetPath.StartsWith(scriptsRoot, StringComparison.Ordinal) ||
                                    paths.ManagedText.IsMultilineDocument(relative);
                    var doc = LocalizationDocument.Load(assetPath, multiline);
                    if (doc.Parsed != null)
                        foreach (var record in doc.Parsed.Records)
                            AddText(text, record.Value, assetPath, record.Key);
                }
            }

            return result;
        }

        private static void AddText(LocaleText target, string value, string path, string key)
        {
            if (string.IsNullOrEmpty(value))
                return;
            for (var i = 0; i < value.Length; i++)
            {
                int codepoint;
                if (char.IsHighSurrogate(value[i]) && i + 1 < value.Length && char.IsLowSurrogate(value[i + 1]))
                {
                    codepoint = char.ConvertToUtf32(value[i], value[i + 1]);
                    i++;
                }
                else
                    codepoint = value[i];

                if (!IsRendered(codepoint) || target.Characters.ContainsKey(codepoint))
                    continue;
                target.Characters[codepoint] = (path, key);
            }
        }

        /// <summary>Символ рисуется глифом: не пробельный, не управляющий, не форматный.</summary>
        private static bool IsRendered(int codepoint)
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(codepoint);
            return category != UnicodeCategory.SpaceSeparator && category != UnicodeCategory.LineSeparator &&
                   category != UnicodeCategory.ParagraphSeparator && category != UnicodeCategory.Control &&
                   category != UnicodeCategory.Format && category != UnicodeCategory.Surrogate &&
                   category != UnicodeCategory.OtherNotAssigned;
        }

        #endregion

        #region Report text

        private static string Sample(List<int> missing)
        {
            var sb = new StringBuilder();
            foreach (var c in missing.Take(ListLimit))
                sb.Append(char.ConvertFromUtf32(c));
            if (missing.Count > ListLimit)
                sb.Append('…');
            return sb.ToString();
        }

        private static string Describe(List<int> missing, LocaleText text, List<string> usage)
        {
            var sb = new StringBuilder();
            sb.Append($"нет {missing.Count} символов: ");
            sb.Append(string.Join(" ", missing.Take(ListLimit).Select(c => $"{char.ConvertFromUtf32(c)} U+{c:X4}")));
            if (missing.Count > ListLimit)
                sb.Append(" …");
            sb.Append("; примеры: ");
            sb.Append(string.Join("; ", missing.Take(3).Select(c =>
                $"{char.ConvertFromUtf32(c)} — {Path.GetFileName(text.Characters[c].path)} «{text.Characters[c].key}»")));
            sb.Append("; шрифт используют: ");
            sb.Append(string.Join(", ", usage.Distinct().Take(3).Select(Path.GetFileName)));
            if (usage.Distinct().Count() > 3)
                sb.Append(" …");
            return sb.ToString();
        }

        #endregion

        /// <summary>
        /// Есть ли глиф у шрифта с учётом fallback'ов — как в билде. Кэш на прогон.
        /// </summary>
        private sealed class FontCoverage
        {
            private readonly IReadOnlyCollection<int> _universe;
            private readonly Dictionary<TMP_FontAsset, HashSet<int>> _own = new();

            /// <param name="universe">Все символы, которые будут запрошены: собственные глифы шрифта считаются
            /// по ним разом, исходный файл шрифта загружается один раз.</param>
            public FontCoverage(IReadOnlyCollection<int> universe) => _universe = universe;

            public bool Supports(TMP_FontAsset font, int codepoint) =>
                Supports(font, codepoint, new HashSet<TMP_FontAsset>()) ||
                (TMP_Settings.fallbackFontAssets ?? new List<TMP_FontAsset>())
                .Any(f => f != null && Supports(f, codepoint, new HashSet<TMP_FontAsset>()));

            private bool Supports(TMP_FontAsset font, int codepoint, HashSet<TMP_FontAsset> visited)
            {
                if (font == null || !visited.Add(font))
                    return false;
                if (Own(font, codepoint))
                    return true;
                if (font.fallbackFontAssetTable == null)
                    return false;
                foreach (var fallback in font.fallbackFontAssetTable)
                    if (Supports(fallback, codepoint, visited))
                        return true;
                return false;
            }

            private bool Own(TMP_FontAsset font, int codepoint)
            {
                if (!_own.TryGetValue(font, out var supported))
                    _own[font] = supported = ComputeOwn(font);
                return supported.Contains(codepoint);
            }

            /// <summary>Собственные глифы шрифта среди всех запрашиваемых символов (без fallback'ов).</summary>
            private HashSet<int> ComputeOwn(TMP_FontAsset font)
            {
                var result = new HashSet<int>();
                var lookup = font.characterLookupTable;
                var keepBaked = font.atlasPopulationMode == AtlasPopulationMode.Static || !ClearsOnBuild(font);
                if (keepBaked && lookup != null)
                    foreach (var codepoint in _universe)
                        if (lookup.ContainsKey((uint)codepoint))
                            result.Add(codepoint);

                // Динамический шрифт: недостающее берётся из исходного файла (в билде атлас пополняется из него).
                var source = font.atlasPopulationMode == AtlasPopulationMode.Static ? null : font.sourceFontFile;
                if (source != null && FontEngine.LoadFontFace(source) == FontEngineError.Success)
                    foreach (var codepoint in _universe)
                        if (!result.Contains(codepoint) &&
                            FontEngine.TryGetGlyphIndex((uint)codepoint, out var index) && index != 0)
                            result.Add(codepoint);

                return result;
            }

            private static bool ClearsOnBuild(TMP_FontAsset font)
            {
                var property = new SerializedObject(font).FindProperty("m_ClearDynamicDataOnBuild");
                return property != null && property.boolValue;
            }
        }
    }
}
