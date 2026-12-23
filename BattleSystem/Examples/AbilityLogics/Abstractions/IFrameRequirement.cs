namespace Vortex.BattleSystem.Examples.AbilityLogics.Abstractions
{
    /// <summary>
    /// Реакция, которая работает только на одном виде кадра и с одним приоритетом: на них держится порядок шагов
    /// способности. Сама реакция их называет, а сверяет настройку
    /// <see cref="Controllers.LogicRequirementController"/>.
    /// </summary>
    internal interface IFrameRequirement
    {
        /// <summary>Вид кадра, который должен быть выбран, — ровно один этот</summary>
        string RequiredFrameKind { get; }

        /// <summary>Нужный приоритет</summary>
        int RequiredPriority { get; }
    }
}
