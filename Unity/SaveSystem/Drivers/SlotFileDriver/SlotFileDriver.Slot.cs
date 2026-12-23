using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
using Vortex.Core.Extensions.LogicExtensions;
using Vortex.Core.SaveSystem.Abstraction;
using Vortex.Core.SaveSystem.Reactors;
using Vortex.Unity.FileSystem.Bus;
using Vortex.Unity.SaveSystem.Presets;

namespace Vortex.Unity.SaveSystem.Drivers.SlotFileDriver
{
    /// <summary>
    /// Запись, загрузка и удаление слота.
    /// </summary>
    public sealed partial class SlotFileDriver
    {
        public bool Save(string name, string guid)
        {
            try
            {
                _summary.Name = name;
                _summary.UnixTimestamp = DateTime.UtcNow.ToFileTimeUtc();
                _summary.Version = Application.version;

                FileBus.CreateFolders(GetDirectory());
                WriteAtomic(GetSavePath(guid), ComposeSlot(_summary, Serialize(BuildPreset()).Compress(guid)));
            }
            catch (Exception e)
            {
                Debug.LogError($"[SlotFileDriver] Сейв {guid} не записан: {e.Message}");
                Debug.LogException(e);
                return false;
            }

            var isNew = Keys.Add(guid);
            Summaries[guid] = _summary;

            // Сейв уже записан: сбой ниже его не отменяет
            var oldSummary = GetOldSummaryPath(guid);
            if (File.Exists(oldSummary))
                TryDelete(oldSummary);
            if (isNew)
                IncreaseNumber();
            return true;
        }

        public bool Load(string guid)
        {
            _saveDataIndex.Clear();
            try
            {
                // Версия — из сводки: по ней выбирается коррекция устаревшего сейва. В индекс сводка не кладётся
                if (!Summaries.TryGetValue(guid, out var summary))
                    summary = ReadSummary(guid);

                var xml = SaveReactors.Apply(ReadBody(guid), summary.Version, SaveSettings.GetReactors());
                var folders = Deserialize<SavePreset>(xml).Data
                    .ToDictionary(folder => folder.Id, folder => folder.DataSet.ToDictionary(d => d.Id, d => d.Data));

                foreach (var (id, data) in folders)
                    _saveDataIndex[id] = data;

                Debug.Log($"[SlotFileDriver] Загружен сейв {guid}, версия «{summary.Version}».");
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[SlotFileDriver] Сейв {guid} не загружен: {e.Message}");
                Debug.LogException(e);
                return false;
            }
        }

        /// <remarks>Файл сейва не удалился — исключение: <c>SaveController</c> пишет его в лог и об удалении не
        /// сообщает.</remarks>
        public void Remove(string guid)
        {
            var path = GetSavePath(guid);
            if (File.Exists(path))
                File.Delete(path);
            else
                Debug.LogError($"[SlotFileDriver] Файла сейва нет, удалять нечего: {path}");

            Keys.Remove(guid);
            Summaries.Remove(guid);

            var oldSummary = GetOldSummaryPath(guid);
            if (File.Exists(oldSummary))
                TryDelete(oldSummary);
        }

        private static SavePreset BuildPreset() => new()
        {
            Data = _saveDataIndex.Select(folder => new SaveFolder
            {
                Id = folder.Key,
                DataSet = folder.Value.Select(data => new SaveData { Id = data.Key, Data = data.Value }).ToArray()
            }).ToList()
        };

        /// <summary>Записать во временный файл и подменить им прежний: сорванная запись прежний не портит.</summary>
        private static void WriteAtomic(string path, string text)
        {
            var temp = path + TempExtension;
            using (var stream = new FileStream(temp, FileMode.Create))
            using (var writer = new StreamWriter(stream))
            {
                writer.Write(text);
                writer.Flush();
                // На диск до подмены: иначе при отключении питания прежний файл заменится недописанным
                stream.Flush(true);
            }

            if (File.Exists(path))
                File.Replace(temp, path, null);
            else
                File.Move(temp, path);
        }

        private void IncreaseNumber()
        {
            _increment = GetNumberLastSave() + 1;
            try
            {
                File.WriteAllText(GetIncrementPath(), _increment.ToString(CultureInfo.InvariantCulture));
            }
            catch (Exception e)
            {
                Debug.LogError($"[SlotFileDriver] Счётчик сейвов не записан: {e.Message}");
            }
        }
    }
}
