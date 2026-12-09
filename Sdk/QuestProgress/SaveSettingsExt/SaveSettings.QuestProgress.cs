#if USING_VORTEX_QUESTS
using Sirenix.OdinInspector;
using UnityEngine;

namespace Vortex.Unity.SaveSystem.Presets
{
    /// <summary>
    /// Переключатель метаблока прогресса прохождения по квестам (<c>QuestProgressController</c>). Включённая кнопка
    /// также разрешает пакету создавать свой ассет настроек.
    /// </summary>
    public partial class SaveSettings
    {
        /// <summary>Ключ метаблока прогресса прохождения</summary>
        public const string ProgressMetaKey = "progress";

        [BoxGroup(MetaGroup, order: MetaGroupOrder)]
        [SerializeField, SaveMetaBlock(ProgressMetaKey)]
        [Tooltip("Прогресс прохождения по квестам, 0..100.")]
        private bool progressMeta;
    }
}
#endif
