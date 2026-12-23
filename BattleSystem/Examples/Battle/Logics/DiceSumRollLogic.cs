using System;
using System.Collections.Generic;
using UnityEngine.Scripting;
using Vortex.BattleSystem.Examples.Battle.Abstractions;
using Vortex.BattleSystem.Examples.Battle.Model;
using Vortex.Core.Extensions.ReactiveValues;
using Vortex.Core.RandomSystem;

namespace Vortex.BattleSystem.Examples.Battle.Logics
{
    /// <summary>
    /// Комплектная логика броска — сумма костей: каждое число входа — кость с таким числом граней, результат — сумма
    /// выпавших чисел. Числа даёт <see cref="RandomGenerator"/>.
    /// </summary>
    /// <remarks>
    /// Пустой вход и сумма граней больше 255 — исключение до первой кости: зерно не меняется. Кость с нулём граней
    /// отвергает генератор: записи в журнале нет, но зерно сдвинуто костями, выпавшими до неё.
    /// </remarks>
    [Serializable, Preserve]
    public sealed class DiceSumRollLogic : RollLogic
    {
        private RandomGenerator _generator;
        private IntData _seed;
        private ListData<RollRecord> _journal;
        private object _key;

        /// <inheritdoc/>
        public override string Description =>
            "Сумма костей: каждое число входа — кость с таким числом граней (1–255), результат — сумма выпавших " +
            "чисел. Сумма граней — не больше 255. Пример: (6, 6) — две шестигранные кости, результат 2–12; (100) — " +
            "число от 1 до 100.";

        /// <inheritdoc/>
        public override RollData Init(IReadOnlyList<RollRecord> journal)
        {
            var generator = new RandomGenerator();
            return Start(generator, generator.Init(), journal);
        }

        /// <inheritdoc/>
        public override RollData Init(int seed, IReadOnlyList<RollRecord> journal)
        {
            var generator = new RandomGenerator();
            return Start(generator, generator.Init(seed), journal);
        }

        /// <inheritdoc/>
        /// <exception cref="InvalidOperationException">Логика не запущена</exception>
        /// <exception cref="ArgumentException">Вход пуст</exception>
        /// <exception cref="ArgumentOutOfRangeException">Сумма граней больше 255 или у кости ноль граней</exception>
        public override byte Roll(ReadOnlySpan<byte> input)
        {
            if (_generator == null)
                throw new InvalidOperationException("Бросок до запуска логики броска.");
            if (input.IsEmpty)
                throw new ArgumentException("Вход броска пуст: нужна хотя бы одна кость.", nameof(input));
            var maximum = 0;
            foreach (var sides in input)
                maximum += sides;
            if (maximum > byte.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(input), maximum,
                    $"Сумма граней больше {byte.MaxValue} — результат не поместится в байт.");

            var seed = _seed.Value;
            var rolled = new byte[input.Length];
            byte result = 0;
            for (var i = 0; i < rolled.Length; i++)
            {
                rolled[i] = _generator.Next(input[i]);
                result += rolled[i];
            }

            _journal.Add(new RollRecord(seed, input, rolled, result), _key);
            return result;
        }

        private RollData Start(RandomGenerator generator, IntData seed, IReadOnlyList<RollRecord> journal)
        {
            _generator = generator;
            _seed = seed;
            _key = new object();
            _journal = new ListData<RollRecord>(new List<RollRecord>(journal));
            _journal.SetOwner(_key);
            return new RollData(seed, _journal);
        }
    }
}
