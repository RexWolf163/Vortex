using Sirenix.OdinInspector;
using UnityEngine;

namespace Vortex.Unity.SaveSystem.Presets
{
    /// <summary>
    /// Переключатель метаблока времени прохождения (<c>PlayTimeSaveMeta</c>).
    /// </summary>
    public partial class SaveSettings
    {
        /// <summary>Ключ метаблока времени прохождения</summary>
        public const string PlayTimeMetaKey = "playTime";

        [BoxGroup(MetaGroup, order: MetaGroupOrder)]
        [SerializeField, SaveMetaBlock(PlayTimeMetaKey)]
        [Tooltip("Время прохождения (в состоянии Play), целые секунды.")]
        private bool playTimeMeta;
    }
}
