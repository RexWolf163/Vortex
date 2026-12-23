#if UNITY_EDITOR
using Sirenix.OdinInspector;

namespace Vortex.BattleSystem.Examples.Battle.Abstractions
{
    /// <summary>
    /// Редакторная часть логики броска: имя типа и описание в слоте настроек.
    /// </summary>
    public abstract partial class RollLogic
    {
        /// <summary>Заголовок раскладушки логики в инспекторе — имя её типа</summary>
        protected string LogicTitle => GetType().Name;

        /// <summary>Описание логики над её параметрами</summary>
        [OnInspectorGUI, PropertyOrder(-100), InfoBox("$Description")]
        private void DrawDescription()
        {
        }
    }
}
#endif
