using System;
using Vortex.BattleSystem.Examples.Battle.Model.Enums;

namespace Vortex.BattleSystem.Examples.Battle.Model
{
    /// <summary>
    /// Причина остановки боя в «Отказ»: источник, текст, исключение и этап боя в момент отказа. Неизменяема; создаёт
    /// только вход боя в «Отказ». Правила «сохраняется первая причина» и записи в лог здесь нет — это решает вход в
    /// «Отказ»; в сохранение причина не попадает.
    /// </summary>
    public sealed class BattleFailureReason
    {
        /// <summary>Причина отказа</summary>
        /// <param name="source">Источник; значение вне набора — исключение</param>
        /// <param name="text">Текст причины; пустой — исключение</param>
        /// <param name="exception">Исключение, если причина — исключение; иначе null</param>
        /// <param name="state">Этап боя в момент отказа</param>
        /// <exception cref="ArgumentOutOfRangeException">Источник вне набора</exception>
        /// <exception cref="ArgumentException">Текст пуст</exception>
        internal BattleFailureReason(BattleFailureSource source, string text, Exception exception, BattleState state)
        {
            if (!Enum.IsDefined(typeof(BattleFailureSource), source))
                throw new ArgumentOutOfRangeException(nameof(source), source, "Источник причины отказа вне набора.");
            if (string.IsNullOrEmpty(text))
                throw new ArgumentException("Текст причины отказа пуст.", nameof(text));

            Source = source;
            Text = text;
            Exception = exception;
            State = state;
        }

        /// <summary>Источник причины</summary>
        public BattleFailureSource Source { get; }

        /// <summary>Текст причины, непуст</summary>
        public string Text { get; }

        /// <summary>Исключение, если причина — исключение; иначе null</summary>
        public Exception Exception { get; }

        /// <summary>Этап боя в момент отказа</summary>
        public BattleState State { get; }
    }
}
