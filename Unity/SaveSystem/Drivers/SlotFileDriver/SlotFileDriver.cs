using System;
using System.Collections.Generic;
using UnityEngine;
using Vortex.Core.SaveSystem;
using Vortex.Core.SaveSystem.Abstraction;
using Vortex.Core.SaveSystem.Bus;
using Vortex.Core.SettingsSystem.Bus;
using Vortex.Core.System.Abstractions;
using Vortex.Unity.SaveSystem.Presets;

namespace Vortex.Unity.SaveSystem.Drivers.SlotFileDriver
{
    /// <summary>
    /// Файловый драйвер сейвов: слот — один файл <c>{guid}.save</c>, сводка и тело в нём читаются порознь.
    /// </summary>
    /// <remarks>
    /// На старте собираются только ключи, по именам файлов. Сводка читается по запросу и живёт в памяти до
    /// <see cref="ReleaseSummaries"/>, тело — при загрузке.
    ///
    /// Пара прежнего формата (<c>.save</c> с телом и <c>.summary</c>) читается всегда и меняется только при
    /// перезаписи и удалении. Нечитаемый файл не меняется: ошибка — в лог, сейв выпадает из индекса до перезапуска.
    /// </remarks>
    public sealed partial class SlotFileDriver : Singleton<SlotFileDriver>, IDriver
    {
        /// <summary>Ключи всех сейвов</summary>
        private static readonly HashSet<string> Keys = new();

        /// <summary>Прочитанные сводки; только у сейвов из <see cref="Keys"/></summary>
        private static readonly Dictionary<string, SaveSummary> Summaries = new();

        private static Dictionary<string, Dictionary<string, string>> _saveDataIndex;

        private int _increment = -1;

        /// <summary>Сводка текущего цикла сохранения</summary>
        private SaveSummary _summary;

        public event Action OnInit;

        [RuntimeInitializeOnLoadMethod]
        private static void Run()
        {
            if (!SaveController.SetDriver(Instance))
                Dispose();
        }

        public void Init()
        {
            Settings.OnInit -= CompleteInit;
            Settings.OnInit += CompleteInit;
        }

        private void CompleteInit()
        {
            ScanKeys();
            OnInit?.Invoke();
        }

        public void Destroy()
        {
            // Ничего не держит. Файлы остаются на диске.
        }

        public void SetIndexLink(Dictionary<string, Dictionary<string, string>> index) => _saveDataIndex = index;

        public void BeginSummary()
        {
            _summary = new SaveSummary { Meta = new List<SaveMeta>() };
            _summary.SetMeta(FormatKey, FormatVersion.ToString());
        }

        public void AddMeta(string key, string metadata)
        {
            if (SaveSettings.IsMetaEnabled(key))
                _summary.SetMeta(key, metadata);
        }
    }
}
