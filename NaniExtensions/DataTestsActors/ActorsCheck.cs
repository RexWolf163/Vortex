using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Naninovel;
using UnityEditor;
using Vortex.Unity.DataTestsSystem.Abstractions;
using Vortex.Unity.DataTestsSystem.Config;
using Vortex.Unity.DataTestsSystem.Controllers;
using Vortex.Unity.DataTestsSystem.Models;
using Vortex.Unity.DataTestsSystem.Views;
using Vortex.Unity.DataTestsSystem.Yaml;

namespace Vortex.NaniExtensions.DataTestsActors
{
    /// <summary>
    /// Ресурсы персонажей и фонов Naninovel в Data Tests: у каждого актора конфигурации, чьей реализации нужен
    /// ресурс (префаб, текстуры обликов и т. п.), есть запись в реестре ресурсов Naninovel, и она ведёт на
    /// существующий ассет; каждый персонаж и фон, к которому обращается сценарий, настроен, а облик актора
    /// с ресурсом на облик (спрайтовый фон, спрайтовый персонаж) зарегистрирован.
    /// </summary>
    /// <remarks>
    /// Нужен ли ресурс и один ли он — по атрибуту <see cref="ActorResourcesAttribute"/> реализации: тип ограничения
    /// <c>null</c> — ресурсы не нужны (закадровый персонаж), один ресурс — запись <c>{префикс}/{id}</c>, несколько —
    /// записи обликов <c>{префикс}/{id}/{облик}</c>. Записи ищутся по пути во всём реестре: при сборке Naninovel
    /// регистрирует ресурсы по пути, категория записи на загрузку не влияет.
    /// </remarks>
    public sealed class ActorsCheck : IDataCheck
    {
        public const string CheckId = "nani-actors";

        private const string CategoryOk = "ok";
        private const string CategoryNoResource = "no-resource";
        private const string CategoryLostResource = "lost-resource";
        private const string CategoryUsedLostResource = "used-lost-resource";
        private const string CategoryUnknownActor = "unknown-actor";
        private const string CategoryNoAppearance = "no-appearance";
        private const string CategoryUnknownImplementation = "unknown-implementation";

        private static readonly FindingCategory[] Categories =
        {
            new(CategoryOk, "OK", FindingSeverity.Ok),
            new(CategoryNoResource, "Нет ресурса", FindingSeverity.Error),
            new(CategoryLostResource, "Ресурс потерян", FindingSeverity.Warning),
            new(CategoryUsedLostResource, "Сценарий: ресурс потерян", FindingSeverity.Error),
            new(CategoryUnknownActor, "Нет в конфигурации", FindingSeverity.Error),
            new(CategoryNoAppearance, "Нет облика", FindingSeverity.Error),
            new(CategoryUnknownImplementation, "Неизвестная реализация", FindingSeverity.Warning),
        };

        public string Id => CheckId;

        public string Title => "Nani Actors";

        /// <summary>Как проверять акторов одного вида: конфигурация, её файл и распознавание поз</summary>
        private sealed class KindContext
        {
            public ActorKind Kind;
            public ActorManagerConfiguration Config;
            public ActorMetadata DefaultMeta;
            public string ConfigPath;
            public Func<string, string, bool> IsPose;
        }

        /// <summary>Что нужно реализации актора: ресурсы не нужны, один ресурс или ресурс на облик</summary>
        private enum ResourceNeed
        {
            None,
            Single,
            PerAppearance,
            Unknown
        }

        public CheckReport Run(DataTestsSettings settings, ICheckProgress progress)
        {
            var resources = EditorResources.LoadOrDefault();
            var resourcesPath = AssetDatabase.GetAssetPath(resources);
            var records = resources.GetAllRecords();
            var findings = new List<CheckFinding>();

            var characters = Configuration.GetOrDefault<CharactersConfiguration>();
            var backgrounds = Configuration.GetOrDefault<BackgroundsConfiguration>();
            var kinds = new Dictionary<ActorKind, KindContext>
            {
                [ActorKind.Character] = new()
                {
                    Kind = ActorKind.Character,
                    Config = characters,
                    DefaultMeta = characters.DefaultActorMetadata,
                    ConfigPath = PathOr(characters, resourcesPath),
                    IsPose = (id, name) => characters.GetActorOrSharedPose<CharacterState>(id, name) != null
                },
                [ActorKind.Background] = new()
                {
                    Kind = ActorKind.Background,
                    Config = backgrounds,
                    DefaultMeta = backgrounds.DefaultActorMetadata,
                    ConfigPath = PathOr(backgrounds, resourcesPath),
                    IsPose = (id, name) => backgrounds.GetActorOrSharedPose<BackgroundState>(id, name) != null
                }
            };

            var resolver = new AssetGuidResolver();
            foreach (var context in kinds.Values)
                CheckConfiguration(context, records, resolver, findings);

            var scripts = CollectScripts(resources, settings);
            for (var i = 0; i < scripts.Count; i++)
            {
                var (assetPath, script) = scripts[i];
                if (progress.Report(assetPath, (float)i / scripts.Count))
                    throw new OperationCanceledException();
                foreach (var usage in ActorScriptUsages.Collect(script))
                    CheckUsage(kinds[usage.Kind], usage, assetPath, records, resolver, findings);
            }

            return new CheckReport(CheckId, Title, DateTime.Now, Categories, findings, scripts.Count + 2, 0);
        }

        [MenuItem(DataTestsMenu.Root + "Nani Actors", false, DataTestsMenu.ChecksPriority + 42)]
        private static void RunFromMenu() => DataTestsMenu.RunAndShow<ActorsCheck>();

        #region Configuration

        // Каждый настроенный актор: есть ли нужные реализации ресурсы и живы ли записи
        private static void CheckConfiguration(KindContext context, Dictionary<string, string> records,
            AssetGuidResolver resolver, List<CheckFinding> findings)
        {
            foreach (var id in context.Config.MetadataMap.GetAllIds())
            {
                var meta = context.Config.MetadataMap.GetMetadata(id);
                var location = new FindingLocation(context.ConfigPath, 0, $"{KindTitle(context.Kind)} «{id}»", id, id);
                if (meta == null)
                    continue;

                var prefix = meta.Loader.PathPrefix;
                switch (NeedOf(meta, out var implementation))
                {
                    case ResourceNeed.Unknown:
                        findings.Add(new CheckFinding(location, implementation, null, CategoryUnknownImplementation,
                            "тип реализации не найден — нужен ли ресурс, неизвестно"));
                        break;
                    case ResourceNeed.None:
                        findings.Add(new CheckFinding(location, implementation, null, CategoryOk, "ресурсы не нужны"));
                        break;
                    case ResourceNeed.Single:
                        CheckSingle(location, $"{prefix}/{id}", implementation, records, resolver, findings);
                        break;
                    case ResourceNeed.PerAppearance:
                        CheckAppearances(location, $"{prefix}/{id}/", implementation, records, resolver, findings);
                        break;
                }
            }
        }

        private static void CheckSingle(FindingLocation location, string path, string implementation,
            Dictionary<string, string> records, AssetGuidResolver resolver, List<CheckFinding> findings)
        {
            if (!records.TryGetValue(path, out var guid))
            {
                findings.Add(new CheckFinding(location, path, null, CategoryNoResource,
                    $"{implementation}: в реестре ресурсов Naninovel нет записи «{path}» — в сборке актор не загрузится" +
                    CaseHint(path, records)));
                return;
            }

            AddRecordFinding(location, path, guid, resolver, findings);
        }

        private static void CheckAppearances(FindingLocation location, string pathStart, string implementation,
            Dictionary<string, string> records, AssetGuidResolver resolver, List<CheckFinding> findings)
        {
            var appearances = records.Where(r => r.Key.StartsWith(pathStart, StringComparison.Ordinal))
                .OrderBy(r => r.Key, StringComparer.Ordinal).ToList();
            if (appearances.Count == 0)
            {
                findings.Add(new CheckFinding(location, pathStart + "…", null, CategoryNoResource,
                    $"{implementation}: в реестре ресурсов Naninovel нет ни одного облика «{pathStart}…»"));
                return;
            }

            foreach (var record in appearances)
            {
                var name = record.Key.Substring(pathStart.Length);
                var recordLocation = new FindingLocation(location.AssetPath, 0, location.OwnerLabel, name,
                    location.OwnerKey);
                AddRecordFinding(recordLocation, record.Key, record.Value, resolver, findings);
            }
        }

        private static void AddRecordFinding(FindingLocation location, string path, string guid,
            AssetGuidResolver resolver, List<CheckFinding> findings)
        {
            if (resolver.TryResolve(guid, out var assetPath))
                findings.Add(new CheckFinding(location, path, assetPath, CategoryOk, assetPath));
            else
                findings.Add(new CheckFinding(location, path, null, CategoryLostResource,
                    $"запись «{path}» ведёт на несуществующий ассет (GUID {guid})"));
        }

        #endregion

        #region Scripts

        // Обращение сценария: актор настроен (или берётся по метаданным по умолчанию с ресурсом), облик есть и жив
        private static void CheckUsage(KindContext context, ActorUsage usage, string scriptPath,
            Dictionary<string, string> records, AssetGuidResolver resolver, List<CheckFinding> findings)
        {
            var field = string.IsNullOrEmpty(usage.Appearance) ? usage.Command : $"{usage.Command} {usage.Appearance}";
            var location = new FindingLocation(scriptPath, 0, $"{KindTitle(context.Kind)} «{usage.Id}»", field,
                usage.Id, usage.Line);
            var target = string.IsNullOrEmpty(usage.Appearance) ? usage.Id : $"{usage.Id}.{usage.Appearance}";

            var configured = context.Config.MetadataMap.ContainsId(usage.Id);
            var meta = configured ? context.Config.MetadataMap.GetMetadata(usage.Id) : context.DefaultMeta;
            var prefix = meta.Loader.PathPrefix;
            var need = NeedOf(meta, out var implementation);

            if (!configured)
            {
                var resolvable = need switch
                {
                    ResourceNeed.None => true,
                    ResourceNeed.Single => records.ContainsKey($"{prefix}/{usage.Id}"),
                    ResourceNeed.PerAppearance => records.Keys.Any(k =>
                        k.StartsWith($"{prefix}/{usage.Id}/", StringComparison.Ordinal)),
                    _ => false
                };
                if (!resolvable)
                {
                    findings.Add(new CheckFinding(location, target, null, CategoryUnknownActor,
                        $"{KindTitle(context.Kind)} «{usage.Id}» не настроен в конфигурации Naninovel, а по " +
                        $"метаданным по умолчанию ({implementation}) ресурса нет" + IdCaseHint(context, usage.Id)));
                    return;
                }
            }

            if (need == ResourceNeed.PerAppearance && !string.IsNullOrEmpty(usage.Appearance) &&
                !context.IsPose(usage.Id, usage.Appearance))
            {
                var path = $"{prefix}/{usage.Id}/{usage.Appearance}";
                if (!records.TryGetValue(path, out var guid))
                {
                    findings.Add(new CheckFinding(location, target, null, CategoryNoAppearance,
                        $"облика нет в реестре ресурсов Naninovel: «{path}»" + CaseHint(path, records)));
                    return;
                }

                if (!resolver.TryResolve(guid, out _))
                {
                    findings.Add(new CheckFinding(location, target, null, CategoryUsedLostResource,
                        $"запись облика «{path}» ведёт на несуществующий ассет (GUID {guid}) — в игре облик не загрузится"));
                    return;
                }
            }

            findings.Add(new CheckFinding(location, target, null, CategoryOk,
                configured ? implementation : $"{implementation}, метаданные по умолчанию"));
        }

        // Сценарии из реестра Naninovel; файл без ассета сценария пропускается — его ловит Nani Script Links
        private static List<(string assetPath, Script script)> CollectScripts(EditorResources resources,
            DataTestsSettings settings)
        {
            var prefix = Configuration.GetOrDefault<ScriptsConfiguration>().Loader.PathPrefix;
            var scripts = new List<(string, Script)>();
            foreach (var record in resources.GetAllRecords(prefix).OrderBy(r => r.Key, StringComparer.Ordinal))
            {
                var assetPath = AssetDatabase.GUIDToAssetPath(record.Value);
                if (string.IsNullOrEmpty(assetPath) || ProjectFiles.IsExcluded(assetPath, settings))
                    continue;
                var script = AssetDatabase.LoadAssetAtPath<Script>(assetPath);
                if (script != null)
                    scripts.Add((assetPath, script));
            }

            return scripts;
        }

        #endregion

        #region Helpers

        private static ResourceNeed NeedOf(ActorMetadata meta, out string implementation)
        {
            var type = string.IsNullOrEmpty(meta.Implementation) ? null : Type.GetType(meta.Implementation);
            implementation = type?.Name ?? meta.Implementation ?? "—";
            if (type == null)
                return ResourceNeed.Unknown;
            var attribute = type.GetCustomAttribute<ActorResourcesAttribute>();
            if (attribute == null || attribute.TypeConstraint == null)
                return ResourceNeed.None;
            return attribute.AllowMultiple ? ResourceNeed.PerAppearance : ResourceNeed.Single;
        }

        // Запись, отличающаяся только регистром, — частая причина: подсказка в пояснении
        private static string CaseHint(string path, Dictionary<string, string> records)
        {
            var twin = records.Keys.FirstOrDefault(k => string.Equals(k, path, StringComparison.OrdinalIgnoreCase));
            return twin == null ? string.Empty : $"; есть запись с другим регистром: «{twin}»";
        }

        private static string IdCaseHint(KindContext context, string id)
        {
            var twin = context.Config.MetadataMap.GetAllIds()
                .FirstOrDefault(k => string.Equals(k, id, StringComparison.OrdinalIgnoreCase));
            return twin == null ? string.Empty : $"; есть актор с другим регистром: «{twin}»";
        }

        private static string KindTitle(ActorKind kind) => kind == ActorKind.Character ? "Персонаж" : "Фон";

        private static string PathOr(UnityEngine.Object asset, string fallback)
        {
            var path = AssetDatabase.GetAssetPath(asset);
            return string.IsNullOrEmpty(path) ? fallback : path;
        }

        #endregion
    }
}
