using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Vortex.Unity.DataTestsSystem.Abstractions;
using Vortex.Unity.DataTestsSystem.Config;
using Vortex.Unity.DataTestsSystem.Controllers;
using Vortex.Unity.DataTestsSystem.Models;

namespace Vortex.BattleSystem.Examples.BattleUi.DataTests
{
    /// <summary>
    /// Один прогон раздела «Battle Game»: виды проблем, находки всех частей, доступ к ассетам и текстам
    /// </summary>
    internal sealed class GameBattleCheckRun
    {
        internal static readonly FindingCategory Ok = new("ok", "OK", FindingSeverity.Ok);

        internal static readonly FindingCategory NoRequested = new("battle-request-missing",
            "Бой из сценария: отряда или поля нет", FindingSeverity.Error);

        internal static readonly FindingCategory EmptyRequest = new("battle-request-empty",
            "Бой из сценария: отряд или поле не заданы", FindingSeverity.Error);

        internal static readonly FindingCategory DynamicRequest = new("battle-request-dynamic",
            "Бой из сценария: отряд или поле заданы выражением", FindingSeverity.Warning);

        internal static readonly FindingCategory NoPrefab = new("character-no-prefab",
            "Персонажи: нет префаба пешки", FindingSeverity.Error);

        internal static readonly FindingCategory UnknownTextKey = new("ability-desc-key",
            "Способности: ключ числа в описании, который нечем заменить", FindingSeverity.Error);

        internal static readonly FindingCategory NoValueGroup = new("ability-value-no-group",
            "Способности: числа логики не показываются", FindingSeverity.Warning);

        internal static readonly FindingCategory NoText = new("record-no-text",
            "Записи: нет перевода", FindingSeverity.Warning);

        internal static readonly FindingCategory NoIcon = new("record-no-icon",
            "Записи: нет своей иконки", FindingSeverity.Warning);

        /// <summary>Все виды находок раздела</summary>
        internal static readonly FindingCategory[] Categories =
        {
            Ok, NoRequested, EmptyRequest, DynamicRequest, NoPrefab, UnknownTextKey, NoValueGroup, NoText, NoIcon
        };

        private readonly DataTestsSettings _settings;
        private readonly ICheckProgress _progress;
        private readonly List<CheckFinding> _findings = new();
        private readonly HashSet<string> _scanned = new(StringComparer.Ordinal);

        /// <param name="settings">Настройки проверок данных</param>
        /// <param name="progress">Прогресс и отмена</param>
        internal GameBattleCheckRun(DataTestsSettings settings, ICheckProgress progress)
        {
            _settings = settings;
            _progress = progress;
            Texts = new BattleTexts();
        }

        /// <summary>Переводы проекта</summary>
        internal BattleTexts Texts { get; }

        /// <summary>Находки по порядку добавления</summary>
        internal IReadOnlyList<CheckFinding> Findings => _findings;

        /// <summary>Сколько разных ассетов просмотрено</summary>
        internal int ScannedFiles => _scanned.Count;

        /// <summary>Находка о значении в ассете</summary>
        /// <param name="asset">Ассет</param>
        /// <param name="property">Что в нём проверялось; часть ключа находки</param>
        /// <param name="category">Вид</param>
        /// <param name="details">Пояснение; <c>null</c> — не нужно</param>
        internal void Add(ScriptableObject asset, string property, FindingCategory category, string details = null)
        {
            var path = AssetDatabase.GetAssetPath(asset);
            _findings.Add(new CheckFinding(new FindingLocation(path, 0, asset.name, property, path), asset.name, null,
                category.Id, details));
        }

        /// <summary>Находка о строке сценария</summary>
        /// <param name="path">Путь сценария</param>
        /// <param name="line">Номер строки, с 1</param>
        /// <param name="parameter">Параметр команды; часть ключа находки</param>
        /// <param name="target">Что запрошено</param>
        /// <param name="category">Вид</param>
        /// <param name="details">Пояснение; <c>null</c> — не нужно</param>
        internal void Add(string path, int line, string parameter, string target, FindingCategory category,
            string details = null) =>
            _findings.Add(new CheckFinding(new FindingLocation(path, 0, "@battle", $"{line}: {parameter}", line: line),
                target, null, category.Id, details));

        /// <summary>Загрузить ассеты типа, кроме исключённых папок, по порядку путей</summary>
        /// <typeparam name="T">Точный тип</typeparam>
        /// <exception cref="OperationCanceledException">Пользователь отменил прогон</exception>
        internal List<T> Load<T>() where T : ScriptableObject
        {
            // Поиск идёт по короткому имени: в проекте есть одноимённые пресеты других пространств имён
            var paths = AssetDatabase.FindAssets($"t:{typeof(T).Name}").Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => AssetDatabase.GetMainAssetTypeAtPath(path) == typeof(T)
                               && !ProjectFiles.IsExcluded(path, _settings))
                .OrderBy(path => path, StringComparer.Ordinal).ToList();
            var assets = new List<T>(paths.Count);
            foreach (var path in paths)
            {
                if (_progress.Report(path, (float)assets.Count / paths.Count))
                    throw new OperationCanceledException();
                _scanned.Add(path);
                assets.Add(AssetDatabase.LoadAssetAtPath<T>(path));
            }

            return assets;
        }
    }
}
