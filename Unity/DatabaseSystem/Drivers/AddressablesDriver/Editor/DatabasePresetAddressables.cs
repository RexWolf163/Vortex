#if UNITY_EDITOR && ENABLE_ADDRESSABLES
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using Vortex.Core.DatabaseSystem.Bus;
using Vortex.Core.SettingsSystem.Bus;

namespace Vortex.Unity.DatabaseSystem.Drivers.AddressablesDriver.Editor
{
    /// <summary>Загрузит ли Addressables-драйвер базы пресет</summary>
    public enum PresetAddressablesState
    {
        /// <summary>Пресет Addressable и помечен одной из меток базы — драйвер его загрузит</summary>
        Loaded,

        /// <summary>Пресет не Addressable — драйвер его не увидит</summary>
        NotAddressable,

        /// <summary>Пресет Addressable, но ни одной метки базы из <c>DatabaseSettings</c> на нём нет</summary>
        NoDatabaseLabel
    }

    /// <summary>
    /// Редакторская проверка пресета базы на готовность к загрузке Addressables-драйвером: драйвер грузит
    /// <c>Addressables.LoadAssetsAsync</c> по меткам <c>DatabaseSettings.databaseLabels</c>, поэтому пресет обязан быть
    /// Addressable (явно или через папку) и нести хотя бы одну из этих меток.
    /// </summary>
    public static class DatabasePresetAddressables
    {
        /// <summary>Активен Addressables-драйвер базы</summary>
        public static bool IsDriverActive => Database.GetDriver() is DatabaseDriver;

        /// <summary>Метки базы из <c>DatabaseSettings</c>; не заданы — пустой массив</summary>
        public static string[] Labels => Settings.Data().DatabaseLabels ?? new string[0];

        /// <summary>Состояние ассета по пути <paramref name="assetPath"/> относительно меток <paramref name="labels"/></summary>
        public static PresetAddressablesState GetState(string assetPath, string[] labels)
        {
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            var entry = settings == null
                ? null
                : settings.FindAssetEntry(AssetDatabase.AssetPathToGUID(assetPath), true);
            if (entry == null)
                return PresetAddressablesState.NotAddressable;
            return labels.Any(entry.labels.Contains)
                ? PresetAddressablesState.Loaded
                : PresetAddressablesState.NoDatabaseLabel;
        }

        /// <summary>
        /// Пометить ассеты как пресеты базы: сделать Addressable и повесить <b>первую</b> метку базы. Ассет со своей
        /// записью в Addressables остаётся в своей группе; новый попадает в группу по умолчанию. Отсутствующая в
        /// настройках Addressables метка создаётся. Возвращает число помеченных.
        /// </summary>
        /// <remarks>
        /// Пропускаются (с причиной в <paramref name="skipped"/>, если передан): путь без ассета и ассет, входящий в
        /// Addressables через папку, — метку несёт запись папки, а отдельная запись ассета задвоила бы его в сборке.
        /// </remarks>
        /// <exception cref="InvalidOperationException">Addressable Asset Settings не созданы или метки базы не заданы.</exception>
        public static int MarkAsDatabasePresets(IEnumerable<string> assetPaths, List<string> skipped = null)
        {
            var settings = AddressableAssetSettingsDefaultObject.Settings ??
                           throw new InvalidOperationException(
                               "Addressable Asset Settings не созданы — пометить пресет нельзя.");
            var labels = Labels;
            if (labels.Length == 0 || string.IsNullOrEmpty(labels[0]))
                throw new InvalidOperationException("Метки базы не заданы в DatabaseSettings — пометить пресет нечем.");

            var marked = 0;
            foreach (var assetPath in assetPaths)
            {
                var guid = AssetDatabase.AssetPathToGUID(assetPath);
                if (string.IsNullOrEmpty(guid))
                {
                    skipped?.Add($"{assetPath} — ассет не найден");
                    continue;
                }

                var entry = settings.FindAssetEntry(guid);
                if (entry == null)
                {
                    var viaFolder = settings.FindAssetEntry(guid, true);
                    if (viaFolder != null)
                    {
                        skipped?.Add($"{assetPath} — входит в Addressables через папку (группа " +
                                     $"«{viaFolder.parentGroup?.Name}»): метку вешать на запись папки");
                        continue;
                    }

                    entry = settings.CreateOrMoveEntry(guid, settings.DefaultGroup);
                }

                entry.SetLabel(labels[0], true, true);
                marked++;
            }

            settings.SetDirty(AddressableAssetSettings.ModificationEvent.EntryModified, null, true);
            AssetDatabase.SaveAssets();
            return marked;
        }
    }
}
#endif
