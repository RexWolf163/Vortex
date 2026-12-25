using System;
using Vortex.BattleSystem.Examples.BattleUi.View.Show;
using UnityEngine;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.Unity.UI.Misc;
using Vortex.Unity.UI.UIComponents;

namespace Vortex.BattleSystem.Examples.BattleUi.View.Handlers.Fighters
{
    /// <summary>
    /// Здоровье бойца на экране и его предел: слайдеры и тексты по паттернам, целые единицы. Здоровье —
    /// <see cref="BattleShowBus.GetShownHealth"/>: меняется в момент удара, а не расчёта. Перечитывается при привязке
    /// бойца и по <see cref="BattleShowBus.OnShownChanged"/>
    /// </summary>
    public class FighterHpHandler : DataStorageView<PawnShowData>
    {
        [SerializeField] private SliderView[] sliders;

        /// <summary>
        /// Текст текущего HP; не задан — не выводится
        /// </summary>
        [SerializeField] private UIComponent value;

        /// <summary>
        /// Паттерн текущего HP для <see cref="string.Format(string, object)"/>
        /// </summary>
        [SerializeField] private string valuePattern = "{0:F0}";

        /// <summary>
        /// Текст максимального HP; не задан — не выводится
        /// </summary>
        [SerializeField] private UIComponent maxValue;

        /// <summary>
        /// Паттерн максимального HP для <see cref="string.Format(string, object)"/>
        /// </summary>
        [SerializeField] private string maxValuePattern = "{0:F0}";

        protected override void Init()
        {
            base.Init();
            if (Data != null)
                BattleShowBus.OnShownChanged += Refresh;
        }

        protected override void DeInit()
        {
            BattleShowBus.OnShownChanged -= Refresh;
            base.DeInit();
        }

        /// <summary>
        /// Привязан боец — показать его здоровье
        /// </summary>
        protected override void OnDataUpdated() => Refresh();

        private void Refresh()
        {
            // У павшего здоровье может быть ниже нуля — на экране ноль
            var health = Math.Max(0, BattleShowBus.GetShownHealth(Data.Pawn)) / FixedPoint.Scale;
            var limit = Data.Pawn.GetParameter(ExampleParameterKeys.HpMax).Value.RealValue / FixedPoint.Scale;
            foreach (var slider in sliders)
                slider.Set(health, limit);

            if (value != null)
                value.SetText(string.Format(valuePattern, health));
            if (maxValue != null)
                maxValue.SetText(string.Format(maxValuePattern, limit));
        }
    }
}
