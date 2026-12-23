using System.Collections.Generic;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Model
{
    /// <summary>
    /// Предрасчёты по способностям на время боя. Только хранит: когда считать, что устарело и что убрать, решает
    /// контроллер предрасчёта — единственный писатель. Наружу предрасчёты отдаёт шина пакета.
    /// </summary>
    /// <remarks>
    /// Один экземпляр на сессию игры: при выходе из боя его очищают, а не пересоздают. Лежат здесь только заполненные
    /// предрасчёты. Ключ — сама черта, по ссылке: её id переживает загрузку, а предрасчёт — нет.
    /// </remarks>
    internal sealed class AbilityForecastRegistry
    {
        /// <summary>Предрасчёты по способности — хранилище писателя</summary>
        internal Dictionary<TraitInstance, AbilityForecast> ByAbility { get; } = new();
    }
}
