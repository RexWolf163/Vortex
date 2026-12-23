using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Vortex.Core.SaveSystem.Abstraction;
using Vortex.Core.SettingsSystem.Bus;
using Vortex.Unity.AppSystem.System.TimeSystem;
using Vortex.Unity.FileSystem.Bus;

namespace Vortex.Unity.SaveSystem.Drivers.SlotFileDriver
{
    /// <summary>
    /// Индекс сейвов: ключи и прочитанные сводки, пути файлов.
    /// </summary>
    public sealed partial class SlotFileDriver
    {
        private const string SaveExtension = ".save";
        private const string OldSummaryExtension = ".summary";
        private const string TempExtension = ".tmp";
        private const string IncrementFile = ".in";

        public Dictionary<string, SaveSummary> GetIndex(bool keysOnly = false)
        {
            if (keysOnly)
                return Keys.ToDictionary(guid => guid, _ => default(SaveSummary));

            var index = new Dictionary<string, SaveSummary>();
            // Копия ключей: нечитаемый сейв выпадает из индекса во время обхода
            foreach (var guid in Keys.ToArray())
                if (TryGetSummary(guid, out var summary))
                    index[guid] = summary;
            return index;
        }

        public bool TryGetSummary(string guid, out SaveSummary summary)
        {
            if (Summaries.TryGetValue(guid, out summary))
                return true;
            if (!Keys.Contains(guid))
                return false;

            try
            {
                summary = ReadSummary(guid);
                Summaries[guid] = summary;
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[SlotFileDriver] Сводка сейва {guid} не прочитана, до перезапуска сейв скрыт: " +
                               e.Message);
                Keys.Remove(guid);
                return false;
            }
        }

        /// <remarks>
        /// Отпуск — в ближайшем <c>LateUpdate</c>: после записи сводки просят подряд несколько мест, их команды
        /// сливаются в одну, и файлы не перечитываются по кругу.
        /// </remarks>
        public void ReleaseSummaries() => TimeController.Accumulate(Summaries.Clear, this);

        public int GetNumberLastSave()
        {
            if (_increment >= 0)
                return _increment;

            var path = GetIncrementPath();
            _increment = File.Exists(path) && int.TryParse(File.ReadAllText(path), out var number) ? number : 0;
            return _increment;
        }

        /// <summary>Собрать ключи по именам файлов; содержимое не читается.</summary>
        private static void ScanKeys()
        {
            Keys.Clear();
            Summaries.Clear();

            var directory = GetDirectory();
            if (!Directory.Exists(directory))
                return;

            // Остались от записи, прерванной закрытием приложения
            foreach (var path in Directory.GetFiles(directory, $"*{SaveExtension}{TempExtension}"))
                TryDelete(path);

            foreach (var path in Directory.GetFiles(directory, $"*{SaveExtension}"))
                Keys.Add(Path.GetFileNameWithoutExtension(path));

            foreach (var path in Directory.GetFiles(directory, $"*{OldSummaryExtension}"))
                if (!Keys.Contains(Path.GetFileNameWithoutExtension(path)))
                    Debug.LogError($"[SlotFileDriver] Сводка без тела, сейв не показан: {path}");
        }

        /// <summary>Удалить вспомогательный файл: неудача сейвам не вредит — только ошибка в лог.</summary>
        private static void TryDelete(string path)
        {
            try
            {
                File.Delete(path);
            }
            catch (Exception e)
            {
                Debug.LogError($"[SlotFileDriver] Не удалён файл {path}: {e.Message}");
            }
        }

        private static string GetDirectory() =>
            Path.Combine(FileBus.GetAppPath(), Settings.Data().SavesFolder ?? string.Empty);

        private static string GetSavePath(string guid) => Path.Combine(GetDirectory(), $"{guid}{SaveExtension}");

        private static string GetOldSummaryPath(string guid) =>
            Path.Combine(GetDirectory(), $"{guid}{OldSummaryExtension}");

        private static string GetIncrementPath() => Path.Combine(GetDirectory(), IncrementFile);
    }
}
