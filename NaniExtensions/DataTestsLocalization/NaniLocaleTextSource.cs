using System;
using System.IO;
using Naninovel;
using UnityEditor;
using Vortex.Unity.DataTestsSystem.Checks.Localization;
using Vortex.Unity.DataTestsSystem.Config;
using Vortex.Unity.DataTestsSystem.Controllers;

namespace Vortex.NaniExtensions.DataTestsLocalization
{
    /// <summary>
    /// Тексты Naninovel для проверки Locale Fonts — то, чего нет в <c>LocalizationPreset</c>: исходная локаль —
    /// исходные документы Managed Text и реплики сценариев; остальные локали — значения всех документов папки
    /// локали (Managed Text и сценарии). Исключённые папки пропускаются.
    /// </summary>
    public sealed class NaniLocaleTextSource : ILocaleTextSource
    {
        public void Collect(DataTestsSettings settings, LocaleTextSink sink)
        {
            var paths = NaniLocalizationPaths.Resolve();

            // Исходная локаль: исходные документы Managed Text и реплики сценариев.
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
                        sink.Add(paths.SourceLocale, record.Value, assetPath, record.Key);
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
                        sink.Add(paths.SourceLocale, line.Comment, assetPath, line.Key);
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
                            sink.Add(locale, record.Value, assetPath, record.Key);
                }
            }
        }
    }
}
