using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Serialization;
using UnityEngine;
using Vortex.Core.Extensions.LogicExtensions;
using Vortex.Core.SaveSystem;
using Vortex.Core.SaveSystem.Abstraction;
using Vortex.Core.SaveSystem.Reactors;
using Vortex.Unity.SaveSystem.Presets;

namespace Vortex.Unity.SaveSystem.Drivers.PlayerPrefsDriver
{
    public partial class SaveSystemDriver : IDriver
    {
        private const string SaveKey = "SavesData";
        private const string SaveIncrementKey = "SavesCount";
        private const string SavePrefix = "Save-";
        private const string SaveSummaryPrefix = "SaveSummary-";

        private static readonly Dictionary<string, SaveSummary> Saves = new();

        private static Dictionary<string, Dictionary<string, string>> _saveDataIndex;

        public event Action OnInit;

        /// <summary>
        /// Номер-Инкремент последнего сейва
        /// </summary>
        private int _increment = -1;

        /// <summary>
        /// Сводка текущего цикла сохранения: заводится в <see cref="BeginSummary"/>, копит метаблоки из
        /// <see cref="AddMeta"/>, дописывается и записывается в <see cref="Save"/>.
        /// </summary>
        private SaveSummary _summary;

        public void BeginSummary() => _summary = new SaveSummary { Meta = new List<SaveMeta>() };

        public void AddMeta(string key, string metadata)
        {
            if (SaveSettings.IsMetaEnabled(key))
                _summary.SetMeta(key, metadata);
        }

        public void Init()
        {
            Saves.Clear();
            var saves = PlayerPrefs.GetString(SaveKey);
            if (!saves.IsNullOrWhitespace())
            {
                var ar = saves.Split(';');
                if (ar.Length > 0)
                    foreach (var guid in ar)
                        Saves.Add(guid, GetSaveSummary(guid));
            }

            OnInit?.Invoke();
        }

        public void Destroy()
        {
        }

        /// <summary>
        /// Сохранить сейв по guid
        /// </summary>
        /// <param name="name"></param>
        /// <param name="guid"></param>
        /// <returns><c>false</c> — запись не удалась, ошибка в логе</returns>
        public bool Save(string name, string guid)
        {
            var count = _saveDataIndex.Count;
            var save = new SavePreset
            {
                Data = new List<SaveFolder>()
            };
            var list = _saveDataIndex.Keys.ToArray();
            for (var i = 0; i < count; i++)
            {
                var data = _saveDataIndex[list[i]];
                var xmlStruct = new SaveFolder { Id = list[i], DataSet = new SaveData[data.Count] };
                var j = 0;
                foreach (var key in data.Keys)
                {
                    xmlStruct.DataSet[j++] = new SaveData
                    {
                        Id = key,
                        Data = data[key]
                    };
                }

                save.Data.Add(xmlStruct);
            }

            var isNew = !Saves.ContainsKey(guid);
            if (isNew)
            {
                _increment++;
                PlayerPrefs.SetInt(SaveIncrementKey, _increment);
            }

            try
            {
                var xmls = new XmlSerializer(typeof(SavePreset));
                var sw = new StringWriter();
                xmls.Serialize(sw, save);
                var saveData = sw.ToString();
                PlayerPrefs.SetString(GetSaveName(guid), saveData.Compress(guid));

                // Сводка цикла уже несёт метаблоки (BeginSummary/AddMeta) — дописываем имя, время и версию
                _summary.Name = name;
                _summary.UnixTimestamp = DateTime.UtcNow.ToFileTimeUtc();
                _summary.Version = Application.version;
                var summary = _summary;
                xmls = new XmlSerializer(typeof(SaveSummary));
                sw = new StringWriter();
                xmls.Serialize(sw, summary);
                saveData = sw.ToString();
                PlayerPrefs.SetString(GetSaveSummaryName(guid), saveData);

                Saves[guid] = summary;
                PlayerPrefs.SetString(SaveKey, string.Join(";", Saves.Keys));
                PlayerPrefs.Save();
                return true;
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                if (isNew)
                    _increment--;
                return false;
            }
        }

        /// <summary>
        /// Загрузить сейв по guid
        /// </summary>
        /// <param name="guid"></param>
        /// <returns><c>false</c> — сейв не прочитан, ошибка в логе</returns>
        public bool Load(string guid)
        {
            _saveDataIndex.Clear();
            if (!PlayerPrefs.HasKey(GetSaveName(guid)))
            {
                Debug.LogError($"[SaveSystemDriver] save data #{guid} not found.");
                return false;
            }

            var saveData = PlayerPrefs.GetString(GetSaveName(guid));
            saveData = saveData.Decompress(guid);

            // Коррекция устаревшего сейва идёт по распакованной строке: до разбора читается и то, что новой
            // сборкой уже не разбирается. Версия — из сводки, она прочитана на Init; пусто — самый старый сейв.
            saveData = SaveReactors.Apply(saveData, Saves.TryGetValue(guid, out var summary) ? summary.Version : null,
                SaveSettings.GetReactors());

            var xmls = new XmlSerializer(typeof(SavePreset));
            var save = xmls.Deserialize(new StringReader(saveData)) as SavePreset;
            if (save == null)
            {
                Debug.LogError($"[SaveSystemDriver] Error while loading save data from {guid}.]");
                return false;
            }

            foreach (var item in save.Data)
            {
                var list = new Dictionary<string, string>();
                foreach (var data in item.DataSet)
                    list.Add(data.Id, data.Data);

                _saveDataIndex.AddNew(item.Id, list);
            }

            LogLoaded(guid);
            return true;
        }

        /// <summary>
        /// Лог факта загрузки: имя сейва и версия сборки, которой он записан. Версия печатается, только
        /// если проставлена — у сейвов, записанных до появления поля, она пустая, и «version » ни о чём.
        /// Сводка берётся из индекса (заполнен на Init), перечитывать summary из PlayerPrefs незачем.
        /// </summary>
        private static void LogLoaded(string guid)
        {
            if (!Saves.TryGetValue(guid, out var summary))
                return;

            var version = summary.Version.IsNullOrWhitespace() ? "" : $" | version {summary.Version}";
            Debug.Log($"[SaveSystemDriver] Загружен сейв \"{ShortName(summary.Name)}\"{version} ({guid}).");
        }

        /// <summary>
        /// Имя сейва для лога. Снаружи в имя может быть упаковано превью через разделитель — берём часть
        /// до него: разбирать чужую упаковку драйверу незачем, а тащить base64 картинки в лог тем более.
        /// </summary>
        private static string ShortName(string name)
        {
            if (string.IsNullOrEmpty(name))
                return "<без имени>";

            var cut = name.IndexOf('|');
            return cut >= 0 ? name[..cut] : name;
        }

        public void Remove(string guid)
        {
            if (!PlayerPrefs.HasKey(GetSaveName(guid)))
            {
                Debug.LogError($"[SaveSystemDriver] save summary #{guid} not found.");
                return;
            }

            Saves.Remove(guid);
            PlayerPrefs.SetString(SaveKey, string.Join(";", Saves.Keys));
            PlayerPrefs.DeleteKey(GetSaveName(guid));
            PlayerPrefs.DeleteKey(GetSaveSummaryName(guid));
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Получить описание сейва по guid
        /// </summary>
        /// <param name="guid"></param>
        /// <returns></returns>
        private SaveSummary GetSaveSummary(string guid)
        {
            if (!PlayerPrefs.HasKey(GetSaveName(guid)))
            {
                Debug.LogError($"[SaveSystemDriver] save summary #{guid} not found.");
                return default;
            }

            var saveData = PlayerPrefs.GetString(GetSaveSummaryName(guid));
            var xmls = new XmlSerializer(typeof(SaveSummary));
            var obj = xmls.Deserialize(new StringReader(saveData));
            if (obj is SaveSummary summary)
                return summary;
            Debug.LogError($"[SaveSystemDriver] Error while loading save summary from {guid}.]");
            return default;
        }

        public void SetIndexLink(Dictionary<string, Dictionary<string, string>> index) => _saveDataIndex = index;

        /// <summary>
        /// Формирование названия сейва по guid
        /// </summary>
        /// <param name="guid"></param>
        /// <returns></returns>
        private static string GetSaveName(string guid) => $"{SavePrefix}{guid}";

        /// <summary>
        /// Формирование названия сейва по guid
        /// </summary>
        /// <param name="guid"></param>
        /// <returns></returns>
        private static string GetSaveSummaryName(string guid) => $"{SaveSummaryPrefix}{guid}";

        /// <summary>
        /// Возвращает все существующие сейвы
        /// </summary>
        /// <returns></returns>
        public Dictionary<string, SaveSummary> GetIndex(bool keysOnly = false) =>
            Saves.ToDictionary(s => s.Key, s => keysOnly ? default : s.Value);

        public bool TryGetSummary(string guid, out SaveSummary summary) => Saves.TryGetValue(guid, out summary);

        public void ReleaseSummaries()
        {
            // Сводки читаются только на старте — отпускать нечего
        }

        /// <summary>
        /// Возвращает номер-инкремент последнего сейва
        /// Индексация идет непрерывно
        /// </summary>
        /// <returns></returns>
        public int GetNumberLastSave()
        {
            if (_increment < 0)
                _increment = PlayerPrefs.GetInt(SaveIncrementKey, 0);
            return _increment;
        }
    }
}