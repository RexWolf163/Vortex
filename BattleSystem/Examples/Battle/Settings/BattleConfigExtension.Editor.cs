#if UNITY_EDITOR
using Sirenix.OdinInspector;

namespace Vortex.BattleSystem.Examples.Battle.Settings
{
    /// <summary>
    /// Редакторная часть расширения настроек боя: заголовок раскладушки и описание над полями. Данные не меняет.
    /// </summary>
    public abstract partial class BattleConfigExtension
    {
        /// <summary>Заголовок раскладушки расширения в инспекторе — имя его типа</summary>
        protected string ExtensionTitle => GetType().Name;

        /// <summary>Описание расширения над его полями</summary>
        [OnInspectorGUI, PropertyOrder(-100), InfoBox("$Description")]
        private void DrawDescription()
        {
        }
    }
}
#endif
