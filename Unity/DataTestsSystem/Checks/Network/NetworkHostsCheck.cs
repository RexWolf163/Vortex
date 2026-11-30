using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Vortex.Unity.DataTestsSystem.Abstractions;
using Vortex.Unity.DataTestsSystem.Config;
using Vortex.Unity.DataTestsSystem.Controllers;
using Vortex.Unity.DataTestsSystem.Models;
using Vortex.Unity.DataTestsSystem.Views;
using Vortex.Unity.DataTestsSystem.Yaml;
using Vortex.Unity.NetworkSystem.Model;
using NetworkBus = Vortex.Core.NetworkSystem.Bus.Network;

namespace Vortex.Unity.DataTestsSystem.Checks.Network
{
    /// <summary>
    /// Настройки связи и имена хостов в полях <see cref="QueryTarget"/>: самопроверка конфигурации активного
    /// сетевого драйвера (<see cref="NetworkBus.SelfCheckConfiguration"/>), затем каждое поле
    /// <see cref="QueryTarget"/> в префабах, ассетах и сценах — его хост есть в настройках.
    /// </summary>
    /// <remarks>
    /// Текст ошибки самопроверки берётся из лога: на время вызова проверка слушает
    /// <see cref="Application.logMessageReceived"/>. Настройки с ошибкой — одна находка, поля не проверяются:
    /// хосты не с чем сверить. Поля ищутся разбором YAML (<see cref="QueryTargetScanner"/>); файлы в бинарной
    /// сериализации пропускаются.
    /// </remarks>
    public sealed class NetworkHostsCheck : IDataCheck
    {
        public const string CheckId = "network-hosts";

        private const string CategoryOk = "ok";
        private const string CategorySettings = "settings-error";
        private const string CategoryUnknown = "unknown-host";
        private const string CategoryEmpty = "empty-host";

        private const string SettingsOwner = "Network";
        private const string SettingsField = "Настройки связи";

        private static readonly string[] Extensions = { ".prefab", ".asset", ".unity" };

        private static readonly FindingCategory[] Categories =
        {
            new(CategoryOk, "OK", FindingSeverity.Ok),
            new(CategorySettings, "Настройки связи с ошибками", FindingSeverity.Error),
            new(CategoryUnknown, "Неизвестный хост", FindingSeverity.Error),
            new(CategoryEmpty, "Пустой хост", FindingSeverity.Warning),
        };

        public string Id => CheckId;

        public string Title => "Network Hosts";

        public CheckReport Run(DataTestsSettings settings, ICheckProgress progress)
        {
            var findings = new List<CheckFinding>();
            var settingsLocation = new FindingLocation(SettingsAssetPath(), 0, SettingsOwner, SettingsField);

            var hosts = SelfCheck(out var errors);
            if (hosts == null)
            {
                findings.Add(new CheckFinding(settingsLocation, null, null, CategorySettings,
                    (errors.Count == 0 ? "самопроверка вернула ошибку, текста в логе нет" : string.Join("\n", errors))
                    + "\nХосты полей QueryTarget не проверялись: не с чем сверить."));
                return new CheckReport(CheckId, Title, DateTime.Now, Categories, findings, 0, 0);
            }

            var known = new HashSet<string>(hosts, StringComparer.Ordinal);
            var hostList = string.Join(", ", hosts);
            findings.Add(new CheckFinding(settingsLocation, hostList, null, CategoryOk, $"хостов: {hosts.Count}"));

            var files = ProjectFiles.Collect(Extensions, settings);
            var scanner = new QueryTargetScanner();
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
                foreach (var occurrence in scanner.Scan(path, text))
                    findings.Add(ToFinding(occurrence, known, hostList));
            }

            return new CheckReport(CheckId, Title, DateTime.Now, Categories, findings, scanned, skipped);
        }

        [MenuItem(DataTestsMenu.Root + "Network Hosts", false, DataTestsMenu.ChecksPriority + 50)]
        private static void RunFromMenu() => DataTestsMenu.RunAndShow<NetworkHostsCheck>();

        // Самопроверка с перехватом ошибок лога: их текст — пояснение находки
        private static IReadOnlyList<string> SelfCheck(out List<string> errors)
        {
            var collected = new List<string>();
            void OnLog(string condition, string stackTrace, LogType type)
            {
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                    collected.Add(condition);
            }

            Application.logMessageReceived += OnLog;
            try
            {
                errors = collected;
                return NetworkBus.SelfCheckConfiguration();
            }
            finally
            {
                Application.logMessageReceived -= OnLog;
            }
        }

        private static CheckFinding ToFinding(QueryTargetOccurrence occurrence, HashSet<string> known,
            string hostList)
        {
            var location = new FindingLocation(occurrence.AssetPath, occurrence.FileId, occurrence.OwnerLabel,
                occurrence.FieldPath, occurrence.OwnerKey, occurrence.Line);

            if (occurrence.Host == null)
                return new CheckFinding(location, null, null, CategoryEmpty,
                    Join("хост не выбран — запрос упадёт при запуске", occurrence.Note));
            if (known.Contains(occurrence.Host))
                return new CheckFinding(location, occurrence.Host, null, CategoryOk, occurrence.Note);
            return new CheckFinding(location, occurrence.Host, null, CategoryUnknown,
                Join($"нет в общем списке хостов настроек связи ({hostList})", occurrence.Note));
        }

        private static string Join(string text, string note) => string.IsNullOrEmpty(note) ? text : $"{text}; {note}";

        // Место находки по настройкам: ассет выбора драйверов (какой драйвер — а с ним и ассет настроек —
        // активен). Ассет настроек тест не знает: драйвер его не раскрывает, имя ассета — в тексте ошибки.
        private static string SettingsAssetPath()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:DriverConfig"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!string.IsNullOrEmpty(path))
                    return path;
            }

            return "Assets";
        }
    }
}
