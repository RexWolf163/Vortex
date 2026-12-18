using System;
using Vortex.BattleSystem.BuffSystemV2.Model;
using Vortex.BattleSystem.BuffSystemV2.Model.Enums;

namespace Vortex.BattleSystem.BuffSystemV2.Controllers
{
    /// <summary>
    /// Запись признака «действует» экземплярам одной группы пресета по правилу стэкинга (И-Б3, И-Б4): Ignore — только
    /// сильнейший не отключённый, прочие правила — все не отключённые; отключённый не действует.
    /// </summary>
    /// <remarks>
    /// Решение «кто сильнейший» — <see cref="BuffStackingRules"/>. Отметку пересчёта при изменении ставит вызывающий
    /// (итерация 8); на Загрузке — после связывания всех экземпляров набора. Ядро однопоточно: операции не
    /// потокобезопасны.
    /// </remarks>
    internal static class BuffActivityController
    {
        /// <summary>
        /// Пересчитать «действует» группы пресета
        /// </summary>
        /// <param name="set">Набор носителя</param>
        /// <param name="presetId">Id пресета группы</param>
        /// <param name="behavior">Правило стэкинга описания</param>
        /// <returns>«Действует» хотя бы одного экземпляра изменилось</returns>
        /// <exception cref="ArgumentOutOfRangeException">Неизвестное правило стэкинга</exception>
        internal static bool RefreshGroup(this BuffSet set, string presetId, StackBehavior behavior)
        {
            if (behavior < StackBehavior.Stack || behavior > StackBehavior.Ignore)
                throw new ArgumentOutOfRangeException(nameof(behavior), behavior, "Неизвестное правило стэкинга.");
            var strongest = behavior == StackBehavior.Ignore ? BuffStackingRules.SelectStrongest(set, presetId) : -1;
            var changed = false;
            for (var i = 0; i < set.Count; i++)
            {
                var instance = set.Get(i);
                if (!string.Equals(instance.PresetId, presetId, StringComparison.Ordinal))
                    continue;
                var active = behavior == StackBehavior.Ignore ? i == strongest : !instance.Disabled;
                if (instance.IsActive == active)
                    continue;
                instance.SetActive(active);
                changed = true;
            }

            return changed;
        }
    }
}
