using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using Vortex.Sdk.AudioLocalizationSystemV2.Preset;
using Vortex.Unity.DataTestsSystem.Abstractions;
using Vortex.Unity.DataTestsSystem.Config;
using Vortex.Unity.DataTestsSystem.Controllers;
using Vortex.Unity.DataTestsSystem.Models;
using Vortex.Unity.DataTestsSystem.Views;
using Vortex.Unity.DataTestsSystem.Yaml;

namespace Vortex.Sdk.DataTestsAudioLocalization
{
    /// <summary>
    /// Пресеты озвучки (<see cref="AudioLocaleDataPreset"/>): у каждого есть клип на каждый язык озвучки, ссылки
    /// клипов целы. Находка — пресет × язык. Читает YAML ассетов без загрузки клипов.
    /// </summary>
    /// <remarks>
    /// Языки озвучки — все языки, встреченные в пресетах проекта: язык, который есть у других, но нет у этого
    /// пресета, — «Нет языка». Клип — <c>AssetHandle</c> в <c>[SerializeReference]</c>: прямой
    /// (<c>DirectAssetHandle.asset</c>) или адрессабл (<c>AddressableAssetHandle.reference</c>); null-хэндл или
    /// пустая ссылка — «Нет клипа», GUID без файла — «Потерянный клип». Адрессабельность клипа проверяет
    /// «Addressables».
    /// Ещё по находке на пресет — ключ локализации (<c>textGuid</c>) и аудиоканал (<c>channel</c>) заданы. Наличие
    /// ключа в локализации проверяет «Localization Keys», пустой ключ она не проверяет.
    /// </remarks>
    public sealed class VoicePresetsCheck : IDataCheck
    {
        public const string CheckId = "voice-presets";

        private const string CategoryOk = "ok";
        private const string CategoryNoLanguage = "no-language";
        private const string CategoryNoClip = "no-clip";
        private const string CategoryMissing = "missing-clip";
        private const string CategoryBadLanguage = "bad-language";
        private const string CategoryNoKey = "no-key";
        private const string CategoryNoChannel = "no-channel";

        private const string TextGuidField = "textGuid";
        private const string ChannelField = "channel";

        private static readonly Regex VoiceRegex = new(@"^voices\[(\d+)\]\.(language|audio\.rid)$", RegexOptions.Compiled);
        private static readonly Regex RefRegex = new(@"^references\.RefIds\[(\d+)\]\.(rid|data\.asset|data\.reference\.m_AssetGUID)$", RegexOptions.Compiled);

        private static readonly FindingCategory[] Categories =
        {
            new(CategoryOk, "OK", FindingSeverity.Ok),
            new(CategoryNoLanguage, "Нет языка", FindingSeverity.Error),
            new(CategoryNoClip, "Нет клипа", FindingSeverity.Error),
            new(CategoryMissing, "Потерянный клип", FindingSeverity.Error),
            new(CategoryBadLanguage, "Язык пустой или повторяется", FindingSeverity.Error),
            new(CategoryNoKey, "Нет ключа локализации", FindingSeverity.Error),
            new(CategoryNoChannel, "Нет аудиоканала", FindingSeverity.Error),
        };

        public string Id => CheckId;

        public string Title => "Voice Presets";

        private sealed class Voice
        {
            public string Language;
            public string Rid;
            public int Line;
        }

        /// <summary>Объект SerializeReference: клип (GUID) или его отсутствие.</summary>
        private sealed class Handle
        {
            public bool HasClipField;
            public string ClipGuid;
        }

        private sealed class Preset
        {
            public string AssetPath;
            public UnityYamlDocument Document;

            // Пустое значение YAML-разбор не сообщает: null — поле пустое
            public string TextGuid;
            public int TextGuidLine;
            public string Channel;
            public int ChannelLine;
            public readonly SortedDictionary<int, Voice> Voices = new();
            public readonly Dictionary<string, Handle> HandlesByRid = new(StringComparer.Ordinal);
        }

        public CheckReport Run(DataTestsSettings settings, ICheckProgress progress)
        {
            var typeName = typeof(AudioLocaleDataPreset).FullName;
            var files = ProjectFiles.Collect(new[] { ".asset" }, settings);
            var presets = new List<Preset>();
            int scanned = 0, skipped = 0;

            for (var i = 0; i < files.Count; i++)
            {
                var path = files[i];
                if (progress.Report(path, 0.8f * i / files.Count))
                    throw new OperationCanceledException();

                var text = File.ReadAllText(path);
                if (!UnityYamlReader.IsTextYaml(text))
                {
                    skipped++;
                    continue;
                }

                scanned++;
                if (text.IndexOf(typeName, StringComparison.Ordinal) < 0)
                    continue;
                presets.AddRange(Parse(path, text, typeName));
            }

            var languages = new SortedSet<string>(
                presets.SelectMany(p => p.Voices.Values).Select(v => v.Language).Where(l => !string.IsNullOrEmpty(l)),
                StringComparer.Ordinal);
            var resolver = new AssetGuidResolver();
            var findings = new List<CheckFinding>();
            foreach (var preset in presets)
                findings.AddRange(Classify(preset, languages, resolver));

            return new CheckReport(CheckId, Title, DateTime.Now, Categories, findings, scanned, skipped);
        }

        [MenuItem(DataTestsMenu.Root + "Voice Presets", false, DataTestsMenu.ChecksPriority + 32)]
        private static void RunFromMenu() => DataTestsMenu.RunAndShow<VoicePresetsCheck>();

        private static IEnumerable<Preset> Parse(string path, string text, string typeName)
        {
            var presets = new Dictionary<UnityYamlDocument, Preset>();
            var refIndexToRid = new Dictionary<(UnityYamlDocument, string), string>();
            var refFields = new List<(UnityYamlDocument doc, string index, string field, string value)>();

            Preset Of(UnityYamlDocument doc)
            {
                if (!presets.TryGetValue(doc, out var preset))
                    presets[doc] = preset = new Preset { AssetPath = path, Document = doc };
                return preset;
            }

            var references = new List<UnityYamlReference>();
            var documents = UnityYamlReader.Read(text, references, (doc, propertyPath, value, line) =>
            {
                if (propertyPath == TextGuidField)
                {
                    var preset = Of(doc);
                    preset.TextGuid = value;
                    preset.TextGuidLine = line;
                    return;
                }

                if (propertyPath == ChannelField)
                {
                    var preset = Of(doc);
                    preset.Channel = value;
                    preset.ChannelLine = line;
                    return;
                }

                var voice = VoiceRegex.Match(propertyPath);
                if (voice.Success)
                {
                    var preset = Of(doc);
                    var index = int.Parse(voice.Groups[1].Value);
                    if (!preset.Voices.TryGetValue(index, out var entry))
                        preset.Voices[index] = entry = new Voice { Line = line };
                    if (voice.Groups[2].Value == "language")
                        entry.Language = value;
                    else
                        entry.Rid = value;
                    return;
                }

                var reference = RefRegex.Match(propertyPath);
                if (!reference.Success)
                    return;
                if (reference.Groups[2].Value == "rid")
                    refIndexToRid[(doc, reference.Groups[1].Value)] = value;
                else
                    refFields.Add((doc, reference.Groups[1].Value, reference.Groups[2].Value, value));
            });

            foreach (var reference in references)
            {
                var match = RefRegex.Match(reference.Path);
                if (match.Success && match.Groups[2].Value == "data.asset")
                    refFields.Add((reference.Document, match.Groups[1].Value, "data.asset", reference.Guid));
            }

            foreach (var (doc, index, field, value) in refFields)
            {
                if (!refIndexToRid.TryGetValue((doc, index), out var rid))
                    continue;
                var handles = Of(doc).HandlesByRid;
                if (!handles.TryGetValue(rid, out var handle))
                    handles[rid] = handle = new Handle();
                handle.HasClipField = true;
                // «{fileID: 0}» у прямого хэндла — пустая ссылка.
                if (AssetGuidResolver.IsGuid(value))
                    handle.ClipGuid = value;
            }

            // Объект хэндла есть, но поле клипа не записано (пустой m_AssetGUID адрессабла не даёт строки).
            foreach (var ((doc, _), rid) in refIndexToRid)
                if (!Of(doc).HandlesByRid.ContainsKey(rid))
                    Of(doc).HandlesByRid[rid] = new Handle();

            foreach (var doc in documents)
                if (!doc.Stripped && DocumentTypeName(doc) == typeName)
                    yield return Of(doc);
        }

        private static IEnumerable<CheckFinding> Classify(Preset preset, SortedSet<string> languages,
            AssetGuidResolver resolver)
        {
            var doc = preset.Document;
            var label = $"AudioLocaleDataPreset «{doc.Name}»";
            var seen = new HashSet<string>(StringComparer.Ordinal);

            var keyLocation = new FindingLocation(preset.AssetPath, doc.FileId, label, TextGuidField, doc.Name,
                preset.TextGuidLine);
            yield return string.IsNullOrWhiteSpace(preset.TextGuid)
                ? new CheckFinding(keyLocation, null, null, CategoryNoKey, "ключ локализации не задан — реплика недостижима")
                : new CheckFinding(keyLocation, preset.TextGuid, null, CategoryOk);

            var channelLocation = new FindingLocation(preset.AssetPath, doc.FileId, label, ChannelField, doc.Name,
                preset.ChannelLine);
            yield return string.IsNullOrWhiteSpace(preset.Channel)
                ? new CheckFinding(channelLocation, null, null, CategoryNoChannel, "аудиоканал не задан — реплика немая")
                : new CheckFinding(channelLocation, preset.Channel, null, CategoryOk);

            foreach (var (index, voice) in preset.Voices)
            {
                var language = voice.Language ?? string.Empty;
                var location = new FindingLocation(preset.AssetPath, doc.FileId, label,
                    $"voices[{index}] {language}", doc.Name, voice.Line);

                if (language.Length == 0 || !seen.Add(language))
                {
                    yield return new CheckFinding(location, language, null, CategoryBadLanguage,
                        language.Length == 0 ? "язык не задан" : $"язык {language} повторяется — словарь голосов не соберётся");
                    continue;
                }

                if (string.IsNullOrEmpty(voice.Rid) || voice.Rid == "-2" ||
                    !preset.HandlesByRid.TryGetValue(voice.Rid, out var handle) || !handle.HasClipField ||
                    handle.ClipGuid == null)
                {
                    yield return new CheckFinding(location, language, null, CategoryNoClip, "клип не назначен");
                    continue;
                }

                yield return resolver.TryResolve(handle.ClipGuid, out var clipPath)
                    ? new CheckFinding(location, handle.ClipGuid, clipPath, CategoryOk)
                    : new CheckFinding(location, handle.ClipGuid, null, CategoryMissing, "файл клипа удалён");
            }

            foreach (var language in languages)
                if (!seen.Contains(language))
                    yield return new CheckFinding(
                        new FindingLocation(preset.AssetPath, doc.FileId, label, $"voices {language}", doc.Name),
                        language, null, CategoryNoLanguage,
                        preset.Voices.Count == 0 ? "список voices пустой" : $"нет озвучки на {language}");
        }

        private static string DocumentTypeName(UnityYamlDocument doc)
        {
            var identifier = doc.EditorClassIdentifier;
            if (!string.IsNullOrEmpty(identifier))
            {
                var sep = identifier.IndexOf("::", StringComparison.Ordinal);
                return sep >= 0 ? identifier.Substring(sep + 2) : identifier;
            }

            if (string.IsNullOrEmpty(doc.ScriptGuid))
                return null;
            var scriptPath = AssetDatabase.GUIDToAssetPath(doc.ScriptGuid);
            var script = string.IsNullOrEmpty(scriptPath) ? null : AssetDatabase.LoadAssetAtPath<MonoScript>(scriptPath);
            return script != null && script.GetClass() != null ? script.GetClass().FullName : null;
        }
    }
}
