using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Vortex.BattleSystem.ImpactRules.Settings;
using Vortex.Unity.DataTestsSystem.Abstractions;
using Vortex.Unity.DataTestsSystem.Config;
using Vortex.Unity.DataTestsSystem.Models;

namespace Vortex.BattleSystem.Examples.DataTests
{
    /// <summary>
    /// Один прогон раздела «Battle»: находки всех частей, просмотренные файлы, доступ к пресетам и ассетам настроек
    /// </summary>
    internal sealed class BattleCheckRun
    {
        /// <summary>Норма — общая для всех частей</summary>
        internal static readonly FindingCategory Ok = new("ok", "OK", FindingSeverity.Ok);

        /// <summary>Ассета настроек нет — общая для всех частей, находка ставится сама</summary>
        internal static readonly FindingCategory NoAsset = new("no-settings-asset", "Нет ассета настроек",
            FindingSeverity.Error);

        private readonly DataTestsSettings _settings;
        private readonly ICheckProgress _progress;
        private readonly List<CheckFinding> _findings = new();
        private readonly HashSet<string> _scanned = new(StringComparer.Ordinal);
        private readonly HashSet<string> _missing = new(StringComparer.Ordinal);

        /// <param name="settings">Настройки проверок данных</param>
        /// <param name="progress">Прогресс и отмена</param>
        internal BattleCheckRun(DataTestsSettings settings, ICheckProgress progress)
        {
            _settings = settings;
            _progress = progress;
        }

        /// <summary>Находки по порядку добавления</summary>
        internal IReadOnlyList<CheckFinding> Findings => _findings;

        /// <summary>Сколько разных файлов просмотрено</summary>
        internal int ScannedFiles => _scanned.Count;

        /// <summary>Дописать находку</summary>
        /// <param name="location">Место</param>
        /// <param name="target">Что проверялось</param>
        /// <param name="category">Вид: норма или проблема, объявленная частью</param>
        /// <param name="details">Пояснение; null — не нужно</param>
        internal void Add(FindingLocation location, string target, FindingCategory category, string details = null) =>
            _findings.Add(new CheckFinding(location, target, null, category.Id, details));

        /// <summary>Пути пресетов указанных типов, кроме исключённых папок, по порядку</summary>
        /// <param name="types">Точные типы пресетов</param>
        internal IReadOnlyCollection<string> FindPresets(params Type[] types) => PresetFiles.Collect(types, _settings);

        /// <summary>Загрузить пресеты по одному, сообщая прогресс</summary>
        /// <typeparam name="T">Тип или база пресетов</typeparam>
        /// <param name="paths">Пути из <see cref="FindPresets"/></param>
        /// <exception cref="OperationCanceledException">Пользователь отменил прогон</exception>
        internal IEnumerable<(string Path, T Preset)> Load<T>(IReadOnlyCollection<string> paths)
            where T : ScriptableObject
        {
            var index = 0;
            foreach (var path in paths)
            {
                if (_progress.Report(path, (float)index++ / paths.Count))
                    throw new OperationCanceledException();

                _scanned.Add(path);
                yield return (path, AssetDatabase.LoadAssetAtPath<T>(path));
            }
        }

        /// <summary>
        /// Найти ассет настроек по типу; его нет или их несколько — находка <see cref="NoAsset"/>, одна на ассет за
        /// прогон
        /// </summary>
        /// <typeparam name="T">Тип ассета</typeparam>
        /// <param name="asset">Ассет; null — его нет или их несколько</param>
        internal bool TryLoadSettings<T>(out T asset) where T : ScriptableObject
        {
            asset = SettingsAssetFinder.Find<T>(out var problem);
            if (asset != null)
            {
                _scanned.Add(AssetDatabase.GetAssetPath(asset));
                return true;
            }

            if (_missing.Add(typeof(T).Name))
                Add(new FindingLocation("Resources", 0, typeof(T).Name, string.Empty), typeof(T).Name, NoAsset,
                    problem);
            return false;
        }

        /// <summary>Место находки в ассете настроек</summary>
        /// <param name="asset">Ассет</param>
        /// <param name="property">Свойство</param>
        internal static FindingLocation Locate(ScriptableObject asset, string property) =>
            new(AssetDatabase.GetAssetPath(asset), 0, asset.GetType().Name, property);
    }
}
