using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.BattleSystem.Traits.Logics;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Traits.Presets
{
    /// <summary>
    /// Пресет способности: общая часть черты и два обязательных слота по одной стратегии — проверка запуска и план
    /// запуска. Тип поля слота — фильтр типов стратегии.
    /// </summary>
    public sealed partial class AbilityPreset : TraitPreset<AbilityDefinition>
    {
        [SerializeReference, InlineProperty, Tooltip("Стратегия проверки запуска: доступность и допустимые цели.")]
        private LaunchCheckStrategy launchCheck;

        [SerializeReference, InlineProperty, Tooltip("Стратегия плана запуска: шаги запуска по очереди.")]
        private LaunchPlanStrategy launchPlan;

        /// <summary>Стратегия проверки запуска</summary>
        public LaunchCheckStrategy LaunchCheck => launchCheck;

        /// <summary>Стратегия плана запуска</summary>
        public LaunchPlanStrategy LaunchPlan => launchPlan;
    }
}
