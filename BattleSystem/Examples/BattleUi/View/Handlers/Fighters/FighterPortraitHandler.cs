using Vortex.BattleSystem.Examples.BattleUi.View.Handlers.Common;
using Vortex.BattleSystem.Examples.BattleUi.View.Show;
using UnityEngine;
using UnityEngine.UI;
using Vortex.BattleSystem.Examples.CharacterBattle;
using Vortex.Unity.EditorTools.Attributes;
using Vortex.Unity.UI.Misc;

namespace Vortex.BattleSystem.Examples.BattleUi.View.Handlers.Fighters
{
    /// <summary>
    /// Портрет бойца из хранилища в <see cref="Image"/> — из держателя иконок боя
    /// (<see cref="BattleIconsHandler.TryGetFighter"/>). Иконки нет — картинка очищается
    /// </summary>
    public class FighterPortraitHandler : DataStorageView<PawnShowData>
    {
        [SerializeField, AutoLink] private Image image;

        /// <summary>
        /// Привязан боец
        /// </summary>
        protected override void OnDataUpdated()
        {
            BattleIconsHandler.TryGetFighter(CharacterParticipant.GetDefinition(Data.Pawn).GuidPreset, out var icon);
            image.sprite = icon;
        }
    }
}
