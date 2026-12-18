using System;
using Vortex.BattleSystem.BuffSystemV2.Model;
using Vortex.BattleSystem.BuffSystemV2.Model.Enums;

namespace Vortex.BattleSystem.BuffSystemV2.Controllers
{
    /// <summary>
    /// Чистые правила стэкинга (ТЗ 1.2; И-Б3; отклонение О-53): ложится ли новый экземпляр и вытесняются ли прежние
    /// того же пресета; кто вытесняем (не врождённый того же пресета); сильнейший не отключённый экземпляр группы
    /// (при равной силе — раньше наложенный).
    /// </summary>
    /// <remarks>
    /// Записи, фактов и исполнения снятия и наложения здесь нет — итерация 8. Обход — <c>for</c> по индексу, без
    /// буферов и выделений. Ядро однопоточно: операции не потокобезопасны.
    /// </remarks>
    internal static class BuffStackingRules
    {
        /// <summary>
        /// Ложится ли новый экземпляр пресета и вытесняются ли прежние: Stack и Ignore — ложится рядом; Replace —
        /// ложится, прежние вытесняются; Refresh — прежний сильнее нового — «потеря баффа», иначе как Replace
        /// </summary>
        /// <param name="set">Набор носителя</param>
        /// <param name="presetId">Id пресета нового экземпляра</param>
        /// <param name="behavior">Правило стэкинга описания</param>
        /// <param name="newPower">Сила нового экземпляра ×100</param>
        /// <param name="displacesPrevious">Прежние вытесняемые экземпляры пресета проходят снятие</param>
        /// <returns>Новый экземпляр ложится</returns>
        /// <exception cref="ArgumentOutOfRangeException">Неизвестное правило стэкинга</exception>
        internal static bool Admits(BuffSet set, string presetId, StackBehavior behavior, int newPower,
            out bool displacesPrevious)
        {
            switch (behavior)
            {
                case StackBehavior.Stack:
                case StackBehavior.Ignore:
                    displacesPrevious = false;
                    return true;
                case StackBehavior.Replace:
                    displacesPrevious = true;
                    return true;
                case StackBehavior.Refresh:
                    for (var i = 0; i < set.Count; i++)
                    {
                        var previous = set.Get(i);
                        if (string.Equals(previous.PresetId, presetId, StringComparison.Ordinal) &&
                            previous.Power > newPower)
                        {
                            displacesPrevious = false;
                            return false;
                        }
                    }

                    displacesPrevious = true;
                    return true;
                default:
                    throw new ArgumentOutOfRangeException(nameof(behavior), behavior, "Неизвестное правило стэкинга.");
            }
        }

        /// <summary>
        /// Экземпляр вытесняется новым того же пресета: тот же пресет и не врождённый (врождённые заменой не снимаются)
        /// </summary>
        /// <param name="instance">Прежний экземпляр</param>
        /// <param name="presetId">Id пресета нового экземпляра</param>
        internal static bool IsDisplaceable(BuffInstance instance, string presetId) =>
            !instance.Innate && string.Equals(instance.PresetId, presetId, StringComparison.Ordinal);

        /// <summary>
        /// Номер сильнейшего не отключённого экземпляра пресета; при равной силе — раньше наложенный
        /// </summary>
        /// <param name="set">Набор носителя</param>
        /// <param name="presetId">Id пресета</param>
        /// <returns>Номер в наборе; −1 — все экземпляры пресета отключены или их нет</returns>
        internal static int SelectStrongest(BuffSet set, string presetId)
        {
            var best = -1;
            var bestPower = 0;
            for (var i = 0; i < set.Count; i++)
            {
                var instance = set.Get(i);
                if (instance.Disabled || !string.Equals(instance.PresetId, presetId, StringComparison.Ordinal))
                    continue;
                if (best >= 0 && instance.Power <= bestPower)
                    continue;
                best = i;
                bestPower = instance.Power;
            }

            return best;
        }
    }
}
