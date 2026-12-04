#if ENABLE_ADDRESSABLES
using System;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Unity.SettingsSystem.Presets;
#if UNITY_EDITOR && ENABLE_ADDRESSABLES
using UnityEditor.AddressableAssets;
using System.Collections.Generic;
using System.Linq;
using Vortex.Unity.DatabaseSystem.Drivers.AddressablesDriver.Editor;
#endif

namespace Vortex.Unity.DatabaseSystem.DbSettings
{
    [Serializable]
    public class DatabaseSettings : SettingsPreset
    {
        [BoxGroup("Addressable Database Driver")]
        [InfoBox("Для выбора доступны только те лейблы, которые назначены ассетам!")]
        [SerializeField, ValueDropdown("GetLabels")]
        private string[] databaseLabels;

        /// <summary>
        /// Группа Addressables для записей базы (GUID группы — переименование группы ссылку не ломает). Нужна только
        /// редактору: правило пресета базы (запись пресета — в этой группе), пометка пресетов и перенос записей базы.
        /// Не задана — группа правилом не проверяется, новые записи — в группу по умолчанию
        /// </summary>
        [BoxGroup("Addressable Database Driver")]
        [SerializeField, ValueDropdown("GetGroups")]
        private string databaseGroup;

        public string[] DatabaseLabels => databaseLabels;

        /// <summary>
        /// GUID группы Addressables для записей базы; не задана — пусто
        /// </summary>
        public string DatabaseGroup => databaseGroup;

#if UNITY_EDITOR
        private string[] GetLabels()
        {
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings == null) return Array.Empty<string>();

            var labels = new HashSet<string>();
            foreach (var group in settings.groups)
            {
                foreach (var entry in group.entries)
                {
                    if (entry.labels == null)
                        continue;
                    foreach (var label in entry.labels)
                    {
                        if (string.IsNullOrEmpty(label))
                            continue;
                        labels.Add(label);
                    }
                }
            }

            return labels.OrderBy(l => l).ToArray();
        }

        /// <summary>
        /// Выпадающий список групп Addressables (без групп только для чтения): имя группы → её GUID
        /// </summary>
        private ValueDropdownList<string> GetGroups()
        {
            var list = new ValueDropdownList<string>();
            foreach (var (name, guid) in DatabasePresetAddressables.GetGroups())
                list.Add(name, guid);
            return list;
        }

        /// <summary>
        /// Перенести все записи базы (записи Addressables с меткой базы) в выбранную группу
        /// </summary>
        [BoxGroup("Addressable Database Driver")]
        [Button("Перенести все записи базы в группу"), EnableIf("@!string.IsNullOrEmpty(databaseGroup)")]
        private void MoveDatabaseEntriesToGroup()
        {
            try
            {
                var moved = DatabasePresetAddressables.MoveDatabaseEntriesToGroup(databaseGroup);
                Debug.Log($"[DatabaseDriver] Перенесено записей базы в группу: {moved}");
            }
            catch (InvalidOperationException e)
            {
                Debug.LogError($"[DatabaseDriver] {e.Message}");
            }
        }
#endif
    }
}
#endif
