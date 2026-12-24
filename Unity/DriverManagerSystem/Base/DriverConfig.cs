using System.Text;
using UnityEngine;
using Vortex.Core.System.Abstractions;
using Vortex.Core.System.Enums;
using Vortex.Unity.CoreAssetsSystem;
using Sirenix.Utilities;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Sirenix.OdinInspector;

#if UNITY_EDITOR
using System.Reflection;
using UnityEditor;
using Vortex.Unity.DataTestsSystem.SelfCheck;
#endif

namespace Vortex.Unity.DriverManagerSystem.Base
{
    /// <summary>
    /// Настройки используемых системами драйверов.
    /// Предназначен для однозначного указания какой именно драйвер будет использоваться системой
    /// (DI паттерн на минималках)
    /// </summary>
    public class DriverConfig : ScriptableObject, ICoreAsset
#if UNITY_EDITOR
        , ISelfCheck
#endif
    {
#if UNITY_EDITOR
        /// <summary>Самопроверка для Data Tests: ассет в папках <c>Resources</c> должен быть один.</summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck() => SelfCheckResourcesDuplicates.Check(this);
#endif

        [InfoBox("$GetLoadProblems", InfoMessageType.Error, VisibleIf = nameof(HasLoadProblems))]
        [SerializeReference, HideReferenceObjectPicker, ListDrawerSettings(HideAddButton = true, IsReadOnly = true)]
        private DriverRecord[] drivers = new DriverRecord[0];

        // Плашка загрузки драйверов: считается при отрисовке инспектора, в ассет не пишется
        private bool HasLoadProblems => !string.IsNullOrEmpty(GetLoadProblems());

        private string GetLoadProblems()
        {
#if UNITY_EDITOR
            return CollectLoadProblems();
#else
            return string.Empty;
#endif
        }

        [InfoBox("Искать драйверы только в ru.vortex* пакетах")] [SerializeField]
        private bool onlyInVortexSearch = true;

        /*
        /// <summary>
        /// Возвращает назначенный указанной системе драйвер
        /// </summary>
        /// <param name="systemName"></param>
        /// <returns></returns>
        public string GetDriverForSystem(string systemName)
        {
            var rec = drivers.FirstOrDefault(r => r.SystemType == systemName);
            if (rec == null)
                return null;
            return rec.DriverType;
        }

*/
#if UNITY_EDITOR

        private static bool _verified = false;

        [InitializeOnLoadMethod]
        private static void OnLoadRun()
        {
            if (_verified)
                return;
            _verified = true;
            var res = Resources.LoadAll<DriverConfig>("");
            if (res == null || res.Length == 0)
                return;
            var inst = res[0];
            inst.ReloadList();

            if (inst.drivers.Any(r => r.DriverType.IsNullOrWhitespace() || r.SystemType.IsNullOrWhitespace()))
                return;

            var text = inst.GetFileContent();
            var assetsPath = Application.dataPath;
            var allFiles = Directory.GetFiles(assetsPath, CfgFileName, SearchOption.AllDirectories);

            if (allFiles.Length <= 0)
            {
                Debug.Log($"[DriverConfig] Не найден файл DriversGenericList.cs.");
                return;
            }

            var targetPath = allFiles[0];
            var file = File.ReadAllText(targetPath);
            if (!file.Equals(text))
                Debug.LogWarning(
                    "[DriverConfig] \u26a0 Сохраненный файл конфигурации драйверов не соответствует таблице драйверов в ассете конфигурации");
        }

        [InfoBox("Сканирование системы и перезаполнение таблицы драйверов")]
        [Button("Reload")]
        private void ReloadList()
        {
            var assemblies = AppDomain.CurrentDomain.GetAssemblies();
            if (onlyInVortexSearch)
                assemblies = assemblies.Where(a => a.FullName.StartsWith("ru.vortex")).ToArray();

            var result = new List<DriverRecord>();
            var index = drivers?.Select(d => d.SystemType).Where(s => !s.IsNullOrWhitespace())
                .ToArray() ?? Array.Empty<string>();
            foreach (var assembly in assemblies)
            {
                var types = assembly.GetTypes().Where(t =>
                    !t.IsAbstract
                    && !t.IsInterface
                    && typeof(ISystemController).IsAssignableFrom(t));

                foreach (var system in types)
                {
                    var typeName = system.AssemblyQualifiedName;
                    if (drivers != null && index.Contains(typeName))
                    {
                        result.Add(drivers.FirstOrDefault(d => d.SystemType == typeName));
                        continue;
                    }

                    var rec = new DriverRecord(system.AssemblyQualifiedName);
                    result.Add(rec);
                }
            }

            drivers = result.ToArray();
        }

        private const string CfgFileName = "DriversGenericList.cs";

        private const string SwitchedOffDriver = "[off]";

        // Есть ли у типа драйвера редакторская регистрация; считается один раз на домен
        private static readonly Dictionary<Type, bool> EditorRegistrationCache = new();

        /// <summary>
        /// Пройти по списку и собрать системы с проблемой подключения драйвера: подключение запускалось
        /// и не завершилось (исключение подключения или инициализации, отметка ядра <see cref="DriverInitRegistry"/>);
        /// вне Play — ещё и системы, чей выбранный драйвер регистрируется в редакторе (метод с
        /// <c>[InitializeOnLoadMethod]</c>), но подключение не запускалось. Считается при отрисовке инспектора:
        /// когда он открыт, загрузка уже закончилась.
        /// </summary>
        private string CollectLoadProblems()
        {
            var problems = new List<string>();
            foreach (var record in drivers ?? new DriverRecord[0])
            {
                if (record == null || record.DriverType.IsNullOrWhitespace() || record.DriverType == SwitchedOffDriver)
                    continue;

                // Таблица устарела (типа нет) — об этом предупреждает проверка файла конфигурации
                var systemType = Type.GetType(record.SystemType);
                var driverType = Type.GetType(record.DriverType);
                if (systemType == null || driverType == null)
                    continue;

                var state = DriverInitRegistry.GetState(systemType);
                if (state == DriverInitState.Started)
                    problems.Add($"«{systemType.Name}»: подключение драйвера «{driverType.Name}» не завершилось — " +
                                 "смотрите исключение в консоли.");
                else if (state == DriverInitState.NotStarted && !EditorApplication.isPlaying
                                                             && HasEditorRegistration(driverType))
                    problems.Add($"«{systemType.Name}»: драйвер «{driverType.Name}» не подключался — регистрацию, " +
                                 "вероятно, оборвало исключение другого драйвера.");
            }

            return problems.Count == 0
                ? string.Empty
                : "Драйверы не загрузились в этом домене:\n" + string.Join("\n", problems);
        }

        private static bool HasEditorRegistration(Type driverType)
        {
            if (EditorRegistrationCache.TryGetValue(driverType, out var cached))
                return cached;

            var result = false;
            for (var type = driverType; type != null && !result; type = type.BaseType)
                foreach (var method in type.GetMethods(BindingFlags.Static | BindingFlags.Public |
                                                       BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    if (method.IsDefined(typeof(InitializeOnLoadMethodAttribute), false))
                    {
                        result = true;
                        break;
                    }

            EditorRegistrationCache[driverType] = result;
            return result;
        }

        [InfoBox("Сохраняет текущий конфиг в файл DriversGenericList.cs в режиме кодогенерации")]
        [Button("Save Config")]
        private void SaveConfig()
        {
            if (drivers.Any(r => r.DriverType.IsNullOrWhitespace()
                                 || r.SystemType.IsNullOrWhitespace()
                                 && r.SystemType == " "))
            {
                Debug.LogError("[DriverConfig] Нельзя сохранять недозаполненный конфиг", this);
                return;
            }

            var assetsPath = Application.dataPath;
            var allFiles = Directory.GetFiles(assetsPath, CfgFileName, SearchOption.AllDirectories);

            if (allFiles.Length <= 0)
            {
                File.Create(Path.Combine(assetsPath, CfgFileName)).Close();
                allFiles = Directory.GetFiles(assetsPath, CfgFileName, SearchOption.AllDirectories);
            }

            var targetPath = allFiles[0];
            File.WriteAllText(targetPath, GetFileContent(), Encoding.UTF8);

            if (targetPath.StartsWith(assetsPath))
            {
                string assetPath = "Assets" + targetPath.Substring(assetsPath.Length).Replace("\\", "/");
                AssetDatabase.ImportAsset(assetPath);
            }

            Debug.Log($"[DriversListFileGenerator] Конфигурация записана");
        }

        /// <summary>
        /// Кодогенерация файла конфигурации
        /// </summary>
        /// <returns></returns>
        private string GetFileContent()
        {
            var sb = new StringBuilder();
            sb.AppendLine("//Автогенерированный конфиг файл. Не изменять в ручную!");
            sb.Append(
                "using System.Collections.Generic;\nusing UnityEngine.Scripting;\n\nnamespace Vortex.Core.System\n{\n    [Preserve]\n    public static class DriversGenericList\n    {\n        [Preserve]\n        public static Dictionary<string, string> WhiteList { get; } = new()\n        {");

            foreach (var driver in drivers)
                sb.Append(
                    $"\n            {{\n                \"{driver.SystemType}\",\n                \"{driver.DriverType}\"\n            }},");
            sb.Append("\n        };\n    }\n}");

            return sb.ToString();
        }
#endif
    }
}