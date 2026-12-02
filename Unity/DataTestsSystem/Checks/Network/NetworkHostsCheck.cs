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
using Vortex.Unity.NetworkSystem.Config;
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
    /// Драйвер сети выключен в ассете выбора драйверов (<c>DriverConfig</c>, «[Switched Off]» или пусто) — сеть не
    /// используется: ни самопроверки настроек, ни проверки полей <see cref="QueryTarget"/> (находок о них нет).
    /// Драйвер выбран, но не подключился — ошибка настроек, как прежде. Текст ошибки самопроверки берётся из лога: на время вызова
    /// проверка слушает <see cref="Application.logMessageReceived"/>. Настройки с ошибкой — одна находка, поля не
    /// проверяются: хосты не с чем сверить. Поля ищутся разбором YAML (<see cref="QueryTargetScanner"/>); файлы в бинарной
    /// сериализации пропускаются.
    /// Ещё — ошибки окружений (<see cref="NetworkSettingsAsset.EnvironmentErrors"/>) каждого ассета настроек связи
    /// в проекте, в том числе неактивных драйверов: самопроверка видит только ассет активного. Ошибки активного
    /// ассета при этом показаны дважды — в находке самопроверки и в находке ассета.
    /// Ещё — настройка платформы «Allow downloads over HTTP» (<see cref="PlayerSettings.insecureHttpOption"/>):
    /// ядро http не запрещает, запрет — дело платформы; http во всех сборках — предупреждение. При запрете http
    /// адрес хоста со схемой http в ассете настроек — ошибка; при http только в development-сборках —
    /// предупреждение.
    /// </remarks>
    public sealed class NetworkHostsCheck : IDataCheck
    {
        public const string CheckId = "network-hosts";

        private const string CategoryOk = "ok";
        private const string CategorySettings = "settings-error";
        private const string CategoryUnknown = "unknown-host";
        private const string CategoryEmpty = "empty-host";
        private const string CategorySettingsAsset = "settings-asset-error";
        private const string CategoryHttpAllowed = "http-allowed";
        private const string CategoryHttpForbidden = "http-host-forbidden";
        private const string CategoryHttpDevOnly = "http-host-dev-only";

        private const string PlayerSettingsPath = "ProjectSettings/ProjectSettings.asset";
        private const string HttpOptionOwner = "PlayerSettings";
        private const string HttpOptionField = "Allow downloads over HTTP";

        private const string SettingsOwner = "Network";
        private const string SettingsField = "Настройки связи";

        private static readonly string[] Extensions = { ".prefab", ".asset", ".unity" };

        private static readonly FindingCategory[] Categories =
        {
            new(CategoryOk, "OK", FindingSeverity.Ok),
            new(CategorySettings, "Настройки связи с ошибками", FindingSeverity.Error),
            new(CategoryUnknown, "Неизвестный хост", FindingSeverity.Error),
            new(CategoryEmpty, "Пустой хост", FindingSeverity.Warning),
            new(CategorySettingsAsset, "Ассет настроек связи с ошибками", FindingSeverity.Error),
            new(CategoryHttpAllowed, "Платформа разрешает http", FindingSeverity.Warning),
            new(CategoryHttpForbidden, "http-хост при запрете http", FindingSeverity.Error),
            new(CategoryHttpDevOnly, "http-хост при http только в development", FindingSeverity.Warning),
        };

        public string Id => CheckId;

        public string Title => "Network Hosts";

        public CheckReport Run(DataTestsSettings settings, ICheckProgress progress)
        {
            var findings = new List<CheckFinding>();
            var settingsLocation = new FindingLocation(SettingsAssetPath(), 0, SettingsOwner, SettingsField);

            findings.Add(CheckHttpOption());
            CheckSettingsAssets(settings, findings);

            // Драйвер сети выключен в DriverConfig — сеть в проекте не используется: настройки связи не проверяются,
            // а хостам полей QueryTarget не с чем сверяться. Выбранный, но не подключившийся драйвер — ошибка ниже
            if (IsNetworkSwitchedOff())
                return new CheckReport(CheckId, Title, DateTime.Now, Categories, findings, 0, 0);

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

        // Настройка платформы «Allow downloads over HTTP»: по ней же Unity настраивает cleartext на Android и ATS на iOS
        private static CheckFinding CheckHttpOption()
        {
            var option = PlayerSettings.insecureHttpOption;
            var location = new FindingLocation(PlayerSettingsPath, 0, HttpOptionOwner, HttpOptionField);
            return option switch
            {
                InsecureHttpOption.NotAllowed => new CheckFinding(location, option.ToString(), null, CategoryOk,
                    "http запрещён — только https"),
                InsecureHttpOption.DevelopmentOnly => new CheckFinding(location, option.ToString(), null, CategoryOk,
                    "http разрешён только в development-сборках"),
                _ => new CheckFinding(location, option.ToString(), null, CategoryHttpAllowed,
                    "http разрешён во всех сборках, включая релизные: запросы и ответы по http идут открытым текстом. " +
                    "Player Settings → Other Settings → Allow downloads over HTTP")
            };
        }

        // Ошибки окружений каждого ассета настроек связи — по находке на ассет
        private static void CheckSettingsAssets(DataTestsSettings settings, List<CheckFinding> findings)
        {
            foreach (var guid in AssetDatabase.FindAssets($"t:{nameof(NetworkSettingsAsset)}"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(path) || ProjectFiles.IsExcluded(path, settings))
                    continue;

                foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (obj is not NetworkSettingsAsset asset)
                        continue;

                    var typeName = asset.GetType().Name;
                    var location = new FindingLocation(path, LocalObjectIds.Get(asset), $"{typeName} «{asset.name}»",
                        "environments", typeName);
                    var errors = asset.EnvironmentErrors();
                    findings.Add(errors == null
                        ? new CheckFinding(location, null, null, CategoryOk)
                        : new CheckFinding(location, null, null, CategorySettingsAsset, errors));
                    CheckHttpHosts(asset, path, typeName, findings);
                }
            }
        }

        // http-адреса хостов при запрете http на платформе: запрет во всех сборках — ошибка, только в релизных —
        // предупреждение. При разрешённом http — без находок (о нём говорит находка настройки платформы).
        private static void CheckHttpHosts(NetworkSettingsAsset asset, string path, string typeName,
            List<CheckFinding> findings)
        {
            var option = PlayerSettings.insecureHttpOption;
            if (option == InsecureHttpOption.AlwaysAllowed)
                return;

            foreach (var environment in asset.Environments)
            foreach (var host in environment.Hosts)
            {
                // Выключенный хост запросов не получает — его адрес не важен
                if (environment.IsHostDisabled(host.Key))
                    continue;
                if (!Uri.TryCreate(host.Value, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttp)
                    continue;

                var location = new FindingLocation(path, LocalObjectIds.Get(asset), $"{typeName} «{asset.name}»",
                    $"environments «{environment.Key}» → {host.Key}", typeName);
                findings.Add(option == InsecureHttpOption.NotAllowed
                    ? new CheckFinding(location, host.Value, null, CategoryHttpForbidden,
                        "http-адрес при запрете http на платформе (Allow downloads over HTTP: Not allowed) — " +
                        "запросы к хосту упадут")
                    : new CheckFinding(location, host.Value, null, CategoryHttpDevOnly,
                        "http-адрес при http только в development-сборках — в релизной сборке запросы к хосту упадут"));
            }
        }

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

        // Значение «[Switched Off]» в выпадашке драйвера (DriverRecord)
        private const string SwitchedOffDriver = "[off]";

        /// <summary>
        /// Драйвер сети в ассете выбора драйверов выключен («[Switched Off]») или не выбран. Записи сети нет или нет
        /// самого ассета — <c>false</c>: о сломанной таблице драйверов проверка молчать не должна. Запись закрыта
        /// (<c>internal</c> в сборке менеджера драйверов) — читается через <see cref="SerializedObject"/> по полям записи
        /// </summary>
        private static bool IsNetworkSwitchedOff()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:DriverConfig"))
            {
                var config = AssetDatabase.LoadAssetAtPath<ScriptableObject>(AssetDatabase.GUIDToAssetPath(guid));
                if (config == null)
                    continue;

                var records = new SerializedObject(config).FindProperty("drivers");
                if (records == null || !records.isArray)
                    continue;

                for (var i = 0; i < records.arraySize; i++)
                {
                    var record = records.GetArrayElementAtIndex(i);
                    var system = record.FindPropertyRelative("<SystemType>k__BackingField")?.stringValue;
                    if (string.IsNullOrEmpty(system) || Type.GetType(system) != typeof(NetworkBus))
                        continue;

                    var driver = record.FindPropertyRelative("<DriverType>k__BackingField")?.stringValue;
                    return string.IsNullOrWhiteSpace(driver) || driver == SwitchedOffDriver;
                }
            }

            return false;
        }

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
