using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using Vortex.Unity.AudioSystem.Presets;
using Vortex.Unity.DataTestsSystem.Abstractions;
using Vortex.Unity.DataTestsSystem.Config;
using Vortex.Unity.DataTestsSystem.Controllers;
using Vortex.Unity.DataTestsSystem.Models;
using Vortex.Unity.DataTestsSystem.Views;
using Vortex.Unity.DataTestsSystem.Yaml;

namespace Vortex.Unity.DataTestsSystem.Checks.Audio
{
    /// <summary>
    /// Пресеты звуков (<c>SoundSamplePreset</c>, <c>SoundSampleAddressablePreset</c>): в списке <c>audioClips</c>
    /// есть клипы, нет пустых слотов и ссылок на удалённые файлы. Читает YAML ассетов без загрузки клипов.
    /// </summary>
    /// <remarks>
    /// Пустой список ломает воспроизведение (в рантайме — null-клип). Адрессабельность клипов проверяет
    /// «Addressables». Находка — пресет × нарушение; без нарушений — одна «OK».
    /// </remarks>
    public sealed class SoundSamplesCheck : IDataCheck
    {
        public const string CheckId = "sound-samples";

        private const string CategoryOk = "ok";
        private const string CategoryNoClips = "no-clips";
        private const string CategoryEmptySlot = "empty-slot";
        private const string CategoryMissing = "missing-clip";

        /// <summary>Адрессабельный вариант компилируется только с ENABLE_ADDRESSABLES — сравнение по имени.</summary>
        private const string AddressablePresetName = "Vortex.Unity.AudioSystem.Presets.SoundSampleAddressablePreset";

        private static readonly Regex ClipRegex = new(@"^audioClips\[(\d+)\](\.(m_AssetGUID|m_EditorAssetChanged))?$",
            RegexOptions.Compiled);

        private static readonly FindingCategory[] Categories =
        {
            new(CategoryOk, "OK", FindingSeverity.Ok),
            new(CategoryNoClips, "Нет клипов", FindingSeverity.Error),
            new(CategoryEmptySlot, "Пустой слот", FindingSeverity.Error),
            new(CategoryMissing, "Потерянный клип", FindingSeverity.Error),
        };

        public string Id => CheckId;

        public string Title => "Sound Samples";

        /// <summary>Слот списка клипов: GUID клипа (пусто — слот пустой).</summary>
        private sealed class Preset
        {
            public readonly SortedDictionary<int, string> Slots = new();
        }

        public CheckReport Run(DataTestsSettings settings, ICheckProgress progress)
        {
            var presetTypes = new HashSet<string>(StringComparer.Ordinal)
            {
                typeof(SoundSamplePreset).FullName, AddressablePresetName
            };
            var files = ProjectFiles.Collect(new[] { ".asset" }, settings);
            var resolver = new AssetGuidResolver();
            var findings = new List<CheckFinding>();
            int scanned = 0, skipped = 0;

            for (var i = 0; i < files.Count; i++)
            {
                var path = files[i];
                if (progress.Report(path, (float)i / files.Count))
                    throw new OperationCanceledException();

                var text = File.ReadAllText(path);
                if (!UnityYamlReader.IsTextYaml(text))
                {
                    skipped++;
                    continue;
                }

                scanned++;
                if (text.IndexOf("audioClips:", StringComparison.Ordinal) < 0)
                    continue;

                var presets = new Dictionary<UnityYamlDocument, Preset>();
                var references = new List<UnityYamlReference>();
                var documents = UnityYamlReader.Read(text, references, (doc, propertyPath, value, _) =>
                {
                    var match = ClipRegex.Match(propertyPath);
                    if (!match.Success)
                        return;
                    var slots = PresetOf(presets, doc).Slots;
                    var index = int.Parse(match.Groups[1].Value);
                    var field = match.Groups[3].Value;
                    if (field == "m_AssetGUID")
                        slots[index] = value;
                    else if (!slots.ContainsKey(index))
                        slots[index] = string.Empty; // «{fileID: 0}» или адрессабл-слот без GUID
                });
                foreach (var reference in references)
                {
                    var match = ClipRegex.Match(reference.Path);
                    if (match.Success && match.Groups[2].Value.Length == 0)
                        PresetOf(presets, reference.Document).Slots[int.Parse(match.Groups[1].Value)] = reference.Guid;
                }

                foreach (var doc in documents)
                {
                    if (doc.Stripped || !presetTypes.Contains(TypeFullName(doc) ?? string.Empty))
                        continue;
                    presets.TryGetValue(doc, out var preset);
                    findings.AddRange(Classify(path, doc, preset ?? new Preset(), resolver));
                }
            }

            return new CheckReport(CheckId, Title, DateTime.Now, Categories, findings, scanned, skipped);
        }

        [MenuItem(DataTestsMenu.Root + "Sound Samples", false, DataTestsMenu.ChecksPriority + 31)]
        private static void RunFromMenu() => DataTestsMenu.RunAndShow<SoundSamplesCheck>();

        private static Preset PresetOf(Dictionary<UnityYamlDocument, Preset> presets, UnityYamlDocument doc)
        {
            if (!presets.TryGetValue(doc, out var preset))
                presets[doc] = preset = new Preset();
            return preset;
        }

        private static IEnumerable<CheckFinding> Classify(string path, UnityYamlDocument doc, Preset preset,
            AssetGuidResolver resolver)
        {
            var label = $"{ShortName(TypeFullName(doc))} «{doc.Name}»";
            var location = new FindingLocation(path, doc.FileId, label, "audioClips", doc.Name);
            if (preset.Slots.Count == 0)
            {
                yield return new CheckFinding(location, null, null, CategoryNoClips, "список audioClips пустой");
                yield break;
            }

            var empty = preset.Slots.Where(s => string.IsNullOrEmpty(s.Value)).Select(s => s.Key).ToList();
            var missing = preset.Slots.Where(s => !string.IsNullOrEmpty(s.Value) && !resolver.TryResolve(s.Value, out _))
                .ToList();

            if (empty.Count > 0)
                yield return new CheckFinding(location, null, null, CategoryEmptySlot,
                    $"пустые слоты: {string.Join(", ", empty.Select(i => $"[{i}]"))} из {preset.Slots.Count}");
            if (missing.Count > 0)
                yield return new CheckFinding(location, missing[0].Value, null, CategoryMissing,
                    $"клип удалён: {string.Join(", ", missing.Select(s => $"[{s.Key}] {s.Value}"))}");
            if (empty.Count == 0 && missing.Count == 0)
                yield return new CheckFinding(location, null, null, CategoryOk, $"клипов: {preset.Slots.Count}");
        }

        private static string TypeFullName(UnityYamlDocument doc)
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

        private static string ShortName(string fullName)
        {
            var dot = fullName.LastIndexOf('.');
            return dot >= 0 ? fullName.Substring(dot + 1) : fullName;
        }
    }
}
