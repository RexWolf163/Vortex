using Vortex.BattleSystem.Examples.BattleUi.Config;
using Vortex.BattleSystem.Examples.BattleUi.View.Show;
using UnityEngine;
using Vortex.BattleSystem.Examples.CharacterBattle;
using Vortex.Core.LocalizationSystem.Bus;
using Vortex.Unity.UI.Misc;
using Vortex.Unity.UI.UIComponents;

namespace Vortex.BattleSystem.Examples.BattleUi.View
{
    /// <summary>
    /// Имя бойца из хранилища в <see cref="UIComponent"/> на текущем языке — общее с журналом боя
    /// (<see cref="BattleGrammarSettings.GetFighterName"/>). Переводит сам, поэтому локализация на UIComponent выключена.
    /// Бойца нет — пустая строка
    /// </summary>
    public class FighterNameView : DataStorageView<PawnShowData>
    {
        [SerializeField] private UIComponent nameText;

        protected override void Init()
        {
            base.Init();
            Localization.OnLocalizationChanged += Refresh;
            if (Data == null)
                Refresh();
        }

        protected override void DeInit()
        {
            Localization.OnLocalizationChanged -= Refresh;
            base.DeInit();
        }

        protected override void OnDataUpdated() => Refresh();

        private void Refresh() => nameText.SetText(Data == null
            ? string.Empty
            : BattleGrammar.Settings.GetFighterName(CharacterParticipant.GetDefinition(Data.Pawn).Name));
    }
}
