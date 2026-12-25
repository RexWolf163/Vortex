using Vortex.BattleSystem.Examples.BattleUi.View.Show;
using UnityEngine;
using Vortex.Unity.UI.Misc;
using Vortex.Unity.UI.UIComponents;

namespace Vortex.BattleSystem.Examples.BattleUi.View.Handlers.Fighters
{
    /// <summary>
    /// Выводит уровень бойца в <see cref="UIComponent"/> по паттерну. За бой уровень не меняется — читается при привязке
    /// бойца
    /// </summary>
    public class FighterLevelHandler : DataStorageView<PawnShowData>
    {
        [SerializeField] private UIComponent value;

        /// <summary>
        /// Паттерн уровня для <see cref="string.Format(string, object)"/>
        /// </summary>
        [SerializeField] private string valuePattern = "{0:F0}";

        /// <summary>
        /// Привязан боец
        /// </summary>
        protected override void OnDataUpdated() => value.SetText(string.Format(valuePattern, Data.Pawn.Level));
    }
}
