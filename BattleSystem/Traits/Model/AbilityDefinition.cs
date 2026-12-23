using Vortex.BattleSystem.Traits.Logics;

namespace Vortex.BattleSystem.Traits.Model
{
    /// <summary>
    /// Описание способности — рабочая копия пресета способности: общая часть черты и по одной стратегии проверки запуска
    /// и плана запуска.
    /// </summary>
    /// <remarks>
    /// Заполненность обоих слотов проверяет DataTests. Стратегии вызывает только исполнитель пакета.
    /// </remarks>
    public sealed class AbilityDefinition : TraitDefinition
    {
        /// <summary>Стратегия проверки запуска</summary>
        public LaunchCheckStrategy LaunchCheck { get; private set; }

        /// <summary>Стратегия плана запуска</summary>
        public LaunchPlanStrategy LaunchPlan { get; private set; }
    }
}
