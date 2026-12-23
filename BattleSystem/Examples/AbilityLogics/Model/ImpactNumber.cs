using System;
using Vortex.BattleSystem.Examples.AbilityLogics.Abstractions;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Vocabulary;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Model
{
    /// <summary>
    /// Число запроса предрасчёта: сколько ударов и целей у способности и с какими шансами, если применить её сейчас.
    /// Содержимое метки <see cref="ExampleJournalTags.AbilityForecast"/>. Урона и лечения среди чисел нет — их показывает
    /// проба.
    /// </summary>
    public sealed class ImpactNumber
    {
        /// <summary>Число воздействия</summary>
        /// <param name="kind">Точный тип вида цели; null — число не относится к виду</param>
        /// <param name="target">Цель; null — общее число</param>
        /// <param name="key">Показатель: <see cref="ImpactNumberKeys"/> или свой ключ логики</param>
        /// <param name="buffId">Id записи баффа в Database; null — число не о баффе</param>
        /// <param name="value">Величина; единицу задаёт показатель</param>
        /// <exception cref="ArgumentException">Показатель пуст; тип — не конкретный вид цели; id баффа — пустая строка
        /// </exception>
        public ImpactNumber(Type kind, ExamplePawn target, string key, string buffId, long value)
        {
            if (string.IsNullOrEmpty(key))
                throw new ArgumentException("Число воздействия без показателя.", nameof(key));
            if (kind != null && !TargetKind.IsConcreteKind(kind))
                throw new ArgumentException($"Число «{key}»: {kind.Name} — не конкретный вид цели.", nameof(kind));
            if (buffId is { Length: 0 })
                throw new ArgumentException($"Число «{key}»: пустой id баффа.", nameof(buffId));
            Kind = kind;
            Target = target;
            Key = key;
            BuffId = buffId;
            Value = value;
        }

        /// <summary>Точный тип вида цели; null — число не относится к виду</summary>
        public Type Kind { get; }

        /// <summary>Цель; null — общее число</summary>
        public ExamplePawn Target { get; }

        /// <summary>Показатель</summary>
        public string Key { get; }

        /// <summary>Id записи баффа в Database; null — число не о баффе</summary>
        public string BuffId { get; }

        /// <summary>Величина; единицу задаёт показатель</summary>
        public long Value { get; }
    }
}
