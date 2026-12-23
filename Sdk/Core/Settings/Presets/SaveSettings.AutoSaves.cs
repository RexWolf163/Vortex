using Sirenix.OdinInspector;
using UnityEngine;

namespace Vortex.Unity.SaveSystem.Presets
{
    /// <summary>
    /// Автосейвы: сколько их хранить. Значения копируются в <c>SettingsModel</c>
    /// </summary>
    public partial class SaveSettings
    {
        private const string AutoSavesGroup = "Автосейвы";

        [BoxGroup(AutoSavesGroup)]
        [InfoBox("Число автосейвов ограничено: после удачной записи нового лишние удаляются, начиная с самого старого. " +
                 "Ручные сейвы не затрагиваются.", VisibleIf = nameof(limitAutoSaves))]
        [InfoBox("Число автосейвов не лимитировано: старые не удаляются.", VisibleIf = "@!limitAutoSaves")]
        [SerializeField, LabelText("Ограничить число автосейвов")]
        private bool limitAutoSaves = true;

        [BoxGroup(AutoSavesGroup)]
        [SerializeField, LabelText("Сколько хранить"), MinValue(1), ShowIf(nameof(limitAutoSaves))]
        private int autoSavesCount = 3;

        public bool LimitAutoSaves => limitAutoSaves;

        public int AutoSavesCount => autoSavesCount;
    }
}
