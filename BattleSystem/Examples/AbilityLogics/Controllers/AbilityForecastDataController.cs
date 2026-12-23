using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.AbilityLogics.Model;
using Vortex.BattleSystem.Traits.Model;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Controllers
{
    /// <summary>
    /// Запись предрасчётов: результат одной способности целиком, пометка «неактуален», удаление и очистка. Вызывает только
    /// контроллер предрасчёта: что и когда считать и нужен ли ещё результат, решает он. Лога и событий здесь нет.
    /// </summary>
    /// <remarks>
    /// Всё, что может отказать, стоит до первой записи: при исключении реестр и предрасчёт не меняются. Предрасчёт
    /// попадает в реестр уже заполненным, а перед удалением помечается неактуальным — у того, кто держит на него ссылку,
    /// он не останется «актуальным».
    /// </remarks>
    internal static class AbilityForecastDataController
    {
        /// <summary>
        /// Записать результат расчёта и пометить предрасчёт актуальным. Предрасчёта способности ещё нет — он создаётся,
        /// есть — меняется содержимое того же объекта
        /// </summary>
        /// <remarks>
        /// Вызывать, только пока расчёт ещё нужен: запоздалый результат снова пометит предрасчёт актуальным, а
        /// убранный — вернёт в реестр. Содержимое проверено черновиком: при отказе числа бывают, если расчёт был.
        /// </remarks>
        /// <param name="registry">Реестр предрасчётов</param>
        /// <param name="draft">Посчитанное по способности</param>
        /// <exception cref="ArgumentNullException">Нет черновика</exception>
        internal static void SetResult(this AbilityForecastRegistry registry, ForecastDraft draft)
        {
            if (draft == null)
                throw new ArgumentNullException(nameof(draft));

            var isNew = !registry.ByAbility.TryGetValue(draft.Ability, out var forecast);
            if (isNew)
                forecast = new AbilityForecast(draft.Ability);
            forecast.IsActual = false;
            forecast.Answer = draft.Answer;
            forecast.SelectableTargets = draft.SelectableTargets;
            forecast.Numbers = draft.Numbers;
            forecast.Trials = draft.Trials;
            forecast.IsActual = true;
            if (isNew)
                registry.ByAbility.Add(draft.Ability, forecast);
        }

        /// <summary>Пометить предрасчёт неактуальным; содержимое остаётся от прошлого расчёта</summary>
        /// <param name="forecast">Предрасчёт</param>
        internal static void SetOutdated(this AbilityForecast forecast) => forecast.IsActual = false;

        /// <summary>
        /// Убрать предрасчёт способности, которой у пешки больше нет. Не вызывать, перебирая реестр: сначала собрать
        /// способности в список
        /// </summary>
        /// <param name="registry">Реестр предрасчётов</param>
        /// <param name="ability">Способность</param>
        /// <exception cref="KeyNotFoundException">Предрасчёта этой способности в реестре нет</exception>
        internal static void Remove(this AbilityForecastRegistry registry, TraitInstance ability)
        {
            if (!registry.ByAbility.TryGetValue(ability, out var forecast))
                throw new KeyNotFoundException($"Удаление предрасчёта: в реестре его нет — {ability}.");
            forecast.SetOutdated();
            registry.ByAbility.Remove(ability);
        }

        /// <summary>Пометить все предрасчёты неактуальными и убрать их; пустой реестр — не ошибка</summary>
        /// <param name="registry">Реестр предрасчётов</param>
        internal static void Clear(this AbilityForecastRegistry registry)
        {
            foreach (var forecast in registry.ByAbility.Values)
                forecast.SetOutdated();
            registry.ByAbility.Clear();
        }
    }
}
