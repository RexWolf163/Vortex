using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.Character.Model;
using Vortex.BattleSystem.Examples.Squad.Model;
using Vortex.Core.DatabaseSystem.Bus;

namespace Vortex.BattleSystem.Examples.Squad.Controllers
{
    /// <summary>
    /// Список ступеней героя: один и тот же герой до и после эволюций. Не хранится — читается по ссылкам пресетов
    /// снизу вверх.
    /// </summary>
    internal static class HeroLineController
    {
        /// <summary>Достижима ли ступень эволюциями: это она сама или любая ступень выше</summary>
        /// <param name="fromGuid">Guid описания, с которого идут вверх</param>
        /// <param name="stageGuid">Guid искомого описания</param>
        /// <exception cref="InvalidOperationException">Ссылки ступеней замкнуты в круг</exception>
        internal static bool Reaches(string fromGuid, string stageGuid)
        {
            var visited = new HashSet<string>(StringComparer.Ordinal);
            for (var guid = fromGuid; !string.IsNullOrEmpty(guid); guid = GetNext(guid))
            {
                if (!visited.Add(guid))
                    throw new InvalidOperationException(
                        $"Ступени героя замкнуты в круг: описание «{guid}» встретилось дважды.");
                if (string.Equals(guid, stageGuid, StringComparison.Ordinal))
                    return true;
            }

            return false;
        }

        /// <summary>Один ли это герой: одна из ступеней достижима от другой</summary>
        /// <param name="guidA">Guid описания</param>
        /// <param name="guidB">Guid другого описания</param>
        /// <exception cref="InvalidOperationException">Ссылки ступеней замкнуты в круг</exception>
        internal static bool IsSameHero(string guidA, string guidB) => Reaches(guidA, guidB) || Reaches(guidB, guidA);

        /// <summary>Следующая ступень; описания или расширения ступени нет — дальше идти некуда</summary>
        private static string GetNext(string guid) =>
            Database.GetRecord<ExampleCharacterDefinition>(guid)?.GetExtension<HeroStage>()?.NextStage;
    }
}
