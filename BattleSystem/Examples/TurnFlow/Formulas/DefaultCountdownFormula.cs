using System;
using UnityEngine;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.Battle.Turns;
using Vortex.BattleSystem.Examples.Vocabulary;
using Vortex.BattleSystem.ImpactRules.Model;

namespace Vortex.BattleSystem.Examples.TurnFlow.Formulas
{
    /// <summary>
    /// Формула отсчёта по умолчанию: <c>max(1, floor(База / max(скорость, 1)))</c> — чем быстрее пешка, тем короче её
    /// отсчёт. «База» — параметр проекта, целое больше нуля.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Скорость приходит в фиксированной точке ×100; скорость меньше единицы считается единицей. Округление —
    /// вниз, как в правиле, а не половиной от нуля, как в общих расчётах фиксированной точки.</item>
    /// <item>Ответ не больше «Базы», поэтому умещается в целое.</item>
    /// <item>«База» не больше нуля — ошибка настройки: расчёт отказывает исключением, а не подставляет ответ.</item>
    /// <item>Имя поля «Базы» заморожено — на нём держатся данные ассета; тип хранится в слоте по имени: перенос —
    /// только с <c>[MovedFrom]</c>.</item>
    /// </list>
    /// </remarks>
    [Serializable, Preserve]
    public sealed partial class DefaultCountdownFormula : CountdownFormula
    {
        /// <summary>«База» по умолчанию — заглушка баланса</summary>
        public const int DefaultBase = 1000;

        [SerializeField, Tooltip("База отсчёта: отсчёт = max(1, floor(База / max(скорость, 1))); больше 0.")]
        private int countdownBase = DefaultBase;

        /// <summary>Описание правила с текущей «Базой»</summary>
        public override string Description =>
            $"Отсчёт = max(1, floor({countdownBase} / max(скорость, 1))) — чем быстрее пешка, тем чаще её ход.";

        /// <summary>Новый отсчёт по скорости пешки</summary>
        /// <param name="value">Игровое значение параметра пешки ×100 по ключу Vocabulary</param>
        /// <returns>Отсчёт в целых единицах, не меньше 1</returns>
        /// <exception cref="InvalidOperationException">«База» не больше нуля</exception>
        public override int Calculate(Func<string, long> value)
        {
            if (!IsValidBase(countdownBase))
                throw new InvalidOperationException(
                    $"{nameof(DefaultCountdownFormula)}: «База» ({nameof(countdownBase)}) = {countdownBase} — " +
                    "должна быть больше 0.");
            var speed = Math.Max(value(ExampleParameterKeys.Speed), FixedPoint.Scale);
            return (int)Math.Max(1L, countdownBase * FixedPoint.Scale / speed);
        }

        /// <summary>«База» допустима: больше нуля — общее правило расчёта и самопроверки</summary>
        /// <param name="value">«База»</param>
        internal static bool IsValidBase(int value) => value > 0;
    }
}
