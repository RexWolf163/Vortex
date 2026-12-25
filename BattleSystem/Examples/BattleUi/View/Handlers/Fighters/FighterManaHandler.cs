using Vortex.BattleSystem.Examples.BattleUi.View.Show;
using UnityEngine;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.Unity.UI.Misc;
using Vortex.Unity.UI.UIComponents;

namespace Vortex.BattleSystem.Examples.BattleUi.View.Handlers.Fighters
{
    /// <summary>
    /// Мана бойца и её предел: слайдеры и тексты по паттернам, целые единицы. Перечитывается при привязке бойца и по
    /// <see cref="BattleShowBus.OnShownChanged"/>; пока удар, который её изменил, не показан, остаётся прежней
    /// </summary>
    public class FighterManaHandler : DataStorageView<PawnShowData>
    {
        [SerializeField] private SliderView[] sliders;

        /// <summary>
        /// Текст текущей маны; не задан — не выводится
        /// </summary>
        [SerializeField] private UIComponent value;

        /// <summary>
        /// Паттерн текущей маны для <see cref="string.Format(string, object)"/>
        /// </summary>
        [SerializeField] private string valuePattern = "{0:F0}";

        /// <summary>
        /// Текст максимальной маны; не задан — не выводится
        /// </summary>
        [SerializeField] private UIComponent maxValue;

        /// <summary>
        /// Паттерн максимальной маны для <see cref="string.Format(string, object)"/>
        /// </summary>
        [SerializeField] private string maxValuePattern = "{0:F0}";

        protected override void Init()
        {
            base.Init();
            if (Data != null)
                BattleShowBus.OnShownChanged += RefreshShown;
        }

        protected override void DeInit()
        {
            BattleShowBus.OnShownChanged -= RefreshShown;
            base.DeInit();
        }

        /// <summary>
        /// Привязан боец — показать его ману
        /// </summary>
        protected override void OnDataUpdated() => Refresh();

        private void RefreshShown()
        {
            if (BattleShowBus.PlayingShow is not { } show || !show.IsWaiting(Data.Pawn))
                Refresh();
        }

        private void Refresh()
        {
            var mana = Data.Pawn.GetParameter(ExampleParameterKeys.Mana).Value.RealValue / FixedPoint.Scale;
            var limit = Data.Pawn.GetParameter(ExampleParameterKeys.ManaMax).Value.RealValue / FixedPoint.Scale;
            foreach (var slider in sliders)
                slider.Set(mana, limit);

            if (value != null)
                value.SetText(string.Format(valuePattern, mana));
            if (maxValue != null)
                maxValue.SetText(string.Format(maxValuePattern, limit));
        }
    }
}
