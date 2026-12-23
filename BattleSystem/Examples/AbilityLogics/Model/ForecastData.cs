using System;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Model
{
    /// <summary>
    /// Данные корня предрасчёта: запрос это или первый шаг запуска и цели по видам. Корень ставится на саму
    /// пешку-владельца, поэтому логики берут цели отсюда, а не из цели кадра.
    /// </summary>
    public sealed class ForecastData
    {
        private ForecastData(bool isLaunch, TargetsByKind targets)
        {
            IsLaunch = isLaunch;
            Targets = targets ?? throw new ArgumentNullException(nameof(targets));
        }

        /// <summary>Запрос: посчитать цену и воздействие, ничего не меняя</summary>
        /// <param name="allowed">Допустимые цели всех видов способности</param>
        /// <exception cref="ArgumentNullException">Нет целей</exception>
        internal static ForecastData Request(TargetsByKind allowed) => new(false, allowed);

        /// <summary>Первый шаг запуска: посчитать цену и при ответе «можно» списать её</summary>
        /// <param name="resolved">Определённые цели; строк случайных видов ещё нет</param>
        /// <exception cref="ArgumentNullException">Нет целей</exception>
        internal static ForecastData Launch(TargetsByKind resolved) => new(true, resolved);

        /// <summary>Первый шаг запуска; иначе — запрос</summary>
        public bool IsLaunch { get; }

        /// <summary>
        /// В запросе — допустимые цели всех видов; при запуске — определённые, без случайных: их выбирают в этой же волне
        /// после ответа «можно»
        /// </summary>
        public TargetsByKind Targets { get; }
    }
}
