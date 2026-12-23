using System;
using System.Collections.Generic;
using Vortex.Core.Extensions.LogicExtensions.SerializationSystem;

namespace Vortex.BattleSystem.Examples.Battle.Model
{
    /// <summary>
    /// Запись журнала бросков — что произошло в одном броске: зерно до броска, вход, выпавшие числа и результат.
    /// Неизменна; создаёт логика броска после завершения броска.
    /// </summary>
    /// <remarks>
    /// Формат сохранения: имя типа, пространство имён, сборка и имена свойств (<c>Seed</c>, <c>Result</c>,
    /// <c>InputData</c>, <c>RolledData</c>) не переименовывать и не переносить.
    /// </remarks>
    [POCO]
    public sealed class RollRecord
    {
        /// <summary>Пустая запись — для сериализатора</summary>
        public RollRecord()
        {
        }

        /// <summary>Запись броска; вход и выпавшие числа копируются</summary>
        /// <param name="seed">Зерно до броска</param>
        /// <param name="input">Вход броска</param>
        /// <param name="rolled">Выпавшие числа в порядке получения от генератора</param>
        /// <param name="result">Результат броска</param>
        public RollRecord(int seed, ReadOnlySpan<byte> input, ReadOnlySpan<byte> rolled, byte result)
        {
            Seed = seed;
            InputData = input.ToArray();
            RolledData = rolled.ToArray();
            Result = result;
        }

        /// <summary>Зерно до броска</summary>
        public int Seed { get; private set; }

        /// <summary>Результат броска</summary>
        public byte Result { get; private set; }

        /// <summary>Вход броска; смысл чисел — в описании логики броска</summary>
        public IReadOnlyList<byte> Input => Array.AsReadOnly(InputData);

        /// <summary>Выпавшие числа в порядке получения от генератора</summary>
        public IReadOnlyList<byte> Rolled => Array.AsReadOnly(RolledData);

        /// <summary>Вход — хранилище для сериализатора</summary>
        [IsPOCO]
        private byte[] InputData { get; set; }

        /// <summary>Выпавшие числа — хранилище для сериализатора</summary>
        [IsPOCO]
        private byte[] RolledData { get; set; }
    }
}
