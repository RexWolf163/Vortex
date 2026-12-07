#if UNITY_EDITOR && ENABLE_ADDRESSABLES
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using Vortex.Core.DatabaseSystem;
using Vortex.Core.DatabaseSystem.Bus;
using Vortex.Core.SettingsSystem.Bus;
using Vortex.Unity.DatabaseSystem.Presets;

namespace Vortex.Unity.DatabaseSystem.Drivers.AddressablesDriver.Editor
{
    /// <summary>Соответствие пресета правилу пресета базы для Addressables-драйвера</summary>
    public enum PresetAddressablesState
    {
        /// <summary>Соответствует правилу: своя запись, ровно одна метка базы, группа базы (если задана)</summary>
        Valid,

        /// <summary>Пресет не Addressable — драйвер его не увидит</summary>
        NotAddressable,

        /// <summary>Пресет Addressable только через запись папки — папки в Addressables не встраиваются</summary>
        ViaFolder,

        /// <summary>Своя запись есть, но ни одной метки базы из <c>DatabaseSettings</c> на ней нет — драйвер не загрузит</summary>
        NoDatabaseLabel,

        /// <summary>На записи больше одной метки базы — драйвер загрузит пресет по разу на каждую</summary>
        SeveralDatabaseLabels,

        /// <summary>Запись не в группе базы из <c>DatabaseSettings</c> (группа задана)</summary>
        WrongGroup
    }

    /// <summary>
    /// Правило пресета базы для Addressables-драйвера и его применение в редакторе. Драйвер грузит
    /// <c>Addressables.LoadAssetsAsync</c> по меткам <c>DatabaseSettings.databaseLabels</c>; правило:
    /// <list type="bullet">
    /// <item>у пресета своя запись в Addressables — не через папку (папки в Addressables не встраиваются);</item>
    /// <item>на записи ровно одна метка базы (с двумя драйвер загрузит пресет дважды);</item>
    /// <item>запись в группе базы <c>DatabaseSettings.databaseGroup</c>, если она задана.</item>
    /// </list>
    /// Проверка — <see cref="GetState"/>, приведение к правилу — <see cref="MarkAsDatabasePresets"/>, перенос всех
    /// записей базы в группу — <see cref="MoveDatabaseEntriesToGroup"/>.
    /// </summary>
    public static class DatabasePresetAddressables
    {
        /// <summary>Активен Addressables-драйвер базы</summary>
        public static bool IsDriverActive => Database.GetDriver() is DatabaseDriver;

        /// <summary>Метки базы из <c>DatabaseSettings</c> (без пустых и повторов, в порядке настроек); не заданы — пустой массив</summary>
        public static string[] Labels =>
            (Settings.Data().DatabaseLabels ?? new string[0]).Where(l => !string.IsNullOrEmpty(l)).Distinct().ToArray();

        /// <summary>GUID группы базы из <c>DatabaseSettings</c>; не задана — пусто</summary>
        public static string GroupGuid => Settings.Data().DatabaseGroup;

        /// <summary>
        /// Соответствие ассета по пути <paramref name="assetPath"/> правилу пресета базы
        /// </summary>
        /// <param name="assetPath">Путь ассета пресета</param>
        /// <param name="labels">Метки базы</param>
        /// <param name="groupGuid">GUID группы базы; пусто — группа не проверяется</param>
        public static PresetAddressablesState GetState(string assetPath, string[] labels, string groupGuid)
        {
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings == null)
                return PresetAddressablesState.NotAddressable;
            var guid = AssetDatabase.AssetPathToGUID(assetPath);
            var entry = settings.FindAssetEntry(guid);
            if (entry == null)
                return settings.FindAssetEntry(guid, true) != null
                    ? PresetAddressablesState.ViaFolder
                    : PresetAddressablesState.NotAddressable;

            var count = labels.Count(entry.labels.Contains);
            if (count == 0)
                return PresetAddressablesState.NoDatabaseLabel;
            if (count > 1)
                return PresetAddressablesState.SeveralDatabaseLabels;
            if (!string.IsNullOrEmpty(groupGuid) && entry.parentGroup?.Guid != groupGuid)
                return PresetAddressablesState.WrongGroup;
            return PresetAddressablesState.Valid;
        }

        /// <summary>
        /// Привести ассеты к правилу пресета базы: нет записи — создаётся в группе базы (не задана — в группе по
        /// умолчанию); на записи остаётся ровно одна метка базы — первая по порядку <c>databaseLabels</c> из уже
        /// стоящих, нет ни одной — первая метка базы; запись переносится в группу базы, если она задана. Отсутствующая
        /// в настройках Addressables метка создаётся. Возвращает число приведённых. Если хоть один пресет приведён,
        /// индекс базы в редакторе перезагружается (<see cref="IDriverEditor.ReloadDatabase"/>).
        /// </summary>
        /// <remarks>
        /// Пропускаются (с причиной в <paramref name="skipped"/>, если передан): путь без ассета и ассет, входящий в
        /// Addressables через папку, — папку надо убрать из Addressables (папки не встраиваются), иначе своя запись
        /// ассета задвоила бы его в сборке.
        /// </remarks>
        /// <exception cref="InvalidOperationException">Addressable Asset Settings не созданы, метки базы не заданы,
        /// группа базы задана, но не найдена или только для чтения.</exception>
        public static int MarkAsDatabasePresets(IEnumerable<string> assetPaths, List<string> skipped = null)
        {
            var settings = AddressableAssetSettingsDefaultObject.Settings ??
                           throw new InvalidOperationException(
                               "Addressable Asset Settings не созданы — пометить пресет нельзя.");
            var labels = Labels;
            if (labels.Length == 0)
                throw new InvalidOperationException("Метки базы не заданы в DatabaseSettings — пометить пресет нечем.");
            var target = FindGroup(settings, GroupGuid);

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
                                     $"«{viaFolder.parentGroup?.Name}»): папки в Addressables не встраиваются — " +
                                     "убрать папку из Addressables, затем пометить пресет");
                        continue;
                    }

                    entry = settings.CreateOrMoveEntry(guid, target ?? settings.DefaultGroup, false, false);
                }

                var present = labels.Where(entry.labels.Contains).ToList();
                var keep = present.Count > 0 ? present[0] : labels[0];
                foreach (var label in present)
                    if (label != keep)
                        entry.SetLabel(label, false, false, false);
                entry.SetLabel(keep, true, true, false);

                if (target != null && entry.parentGroup != target)
                    settings.MoveEntry(entry, target, false, false);
                marked++;
            }

            settings.SetDirty(AddressableAssetSettings.ModificationEvent.EntryModified, null, true);
            AssetDatabase.SaveAssets();
            if (marked > 0)
                ReloadEditorIndex();
            return marked;
        }

        /// <summary>
        /// Группы Addressables, в которые можно перенести записи (без групп только для чтения, например Built In Data):
        /// имя → GUID группы
        /// </summary>
        public static IEnumerable<(string Name, string Guid)> GetGroups()
        {
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings == null)
                yield break;
            foreach (var group in settings.groups)
                if (group != null && !group.ReadOnly)
                    yield return (group.Name, group.Guid);
        }

        /// <summary>
        /// Перенести все записи базы в группу Addressables: явные записи пресетов базы (<see cref="IRecordPreset"/>),
        /// несущие хотя бы одну метку базы из <c>DatabaseSettings</c>. Записи папок (даже с меткой базы — папка не
        /// пресет) и записи других ассетов не трогаются. Записи, уже стоящие в группе, и записи групп только для чтения
        /// тоже. Возвращает число перенесённых. Если хоть одна запись перенесена, индекс базы в редакторе
        /// перезагружается (<see cref="IDriverEditor.ReloadDatabase"/>).
        /// </summary>
        /// <param name="groupGuid">GUID целевой группы</param>
        /// <exception cref="InvalidOperationException">Addressable Asset Settings не созданы, метки базы не заданы, группа
        /// не выбрана, не найдена или только для чтения.</exception>
        public static int MoveDatabaseEntriesToGroup(string groupGuid)
        {
            var settings = AddressableAssetSettingsDefaultObject.Settings ??
                           throw new InvalidOperationException(
                               "Addressable Asset Settings не созданы — переносить нечего.");
            var labels = Labels;
            if (labels.Length == 0)
                throw new InvalidOperationException("Метки базы не заданы в DatabaseSettings — записи базы не определить.");
            var target = FindGroup(settings, groupGuid) ??
                         throw new InvalidOperationException("Группа базы не выбрана в DatabaseSettings.");

            // Список — до переноса: перенос меняет коллекции записей групп
            var entries = settings.groups
                .Where(g => g != null && g != target && !g.ReadOnly)
                .SelectMany(g => g.entries)
                .Where(e => !e.IsFolder && IsRecordPreset(e)
                            && e.labels != null && labels.Any(e.labels.Contains))
                .ToList();
            foreach (var entry in entries)
                settings.MoveEntry(entry, target, false, false);

            if (entries.Count > 0)
            {
                settings.SetDirty(AddressableAssetSettings.ModificationEvent.EntryMoved, entries, true);
                AssetDatabase.SaveAssets();
                ReloadEditorIndex();
            }

            return entries.Count;
        }

        /// <summary>
        /// Перезагрузить индекс базы в редакторе: сам он обновляется только при перезагрузке домена, а правка записей
        /// Addressables его не задевает. Addressables в редакторе к этому моменту уже видит правку — событие
        /// <c>SetDirty</c> сбросило его кэш поиска по меткам.
        /// </summary>
        private static void ReloadEditorIndex() => (Database.GetDriver() as IDriverEditor)?.ReloadDatabase();

        /// <summary>
        /// Группа базы по GUID: пусто — <c>null</c> (группа не задана)
        /// </summary>
        /// <exception cref="InvalidOperationException">Группа задана, но её нет в Addressables или она только для чтения.</exception>
        private static AddressableAssetGroup FindGroup(AddressableAssetSettings settings, string groupGuid)
        {
            if (string.IsNullOrEmpty(groupGuid))
                return null;
            var group = settings.FindGroup(g => g != null && g.Guid == groupGuid) ??
                        throw new InvalidOperationException(
                            "Группа базы из DatabaseSettings не найдена в Addressables — выбрать заново.");
            if (group.ReadOnly)
                throw new InvalidOperationException($"Группа базы «{group.Name}» только для чтения.");
            return group;
        }

        /// <summary>
        /// Запись — ассет пресета базы (главный ассет реализует <see cref="IRecordPreset"/>)
        /// </summary>
        private static bool IsRecordPreset(AddressableAssetEntry entry)
        {
            var type = entry.MainAssetType;
            return type != null && typeof(IRecordPreset).IsAssignableFrom(type);
        }
    }
}
#endif
