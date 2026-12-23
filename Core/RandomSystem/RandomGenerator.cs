using System;
using Vortex.Core.Extensions.ReactiveValues;

namespace Vortex.Core.RandomSystem
{
    /// <summary>
    /// Генератор случайного числа с собственным рядом.
    /// Ряд полностью задан текущим зерном: одинаковые зерно и последовательность граней дают одинаковые числа
    /// на всех платформах. Чтобы продолжить ряд после загрузки, достаточно сохранить зерно и передать его
    /// в <see cref="Init(int)"/>.
    ///
    /// Не потокобезопасен. Для защиты данных не предназначен: по зерну весь ряд предсказуем.
    /// </summary>
    /// <remarks>
    /// Алгоритм (константы, порядок действий) менять нельзя: на нём держатся сохранения и записанные зёрна.
    /// Эталонный ряд для сверки — первые 10 чисел:
    /// <code>
    /// зерно           0, граней   6: 5, 4, 5, 2, 2, 2, 2, 2, 1, 6             зерно после:   774553914
    /// зерно          -1, граней   6: 2, 1, 6, 3, 2, 4, 3, 2, 1, 3             зерно после:   774553913
    /// зерно  2147483647, граней   6: 4, 2, 5, 2, 1, 1, 2, 5, 6, 4             зерно после: -1372929735
    /// зерно       12345, граней 100: 5, 34, 26, 37, 53, 7, 29, 28, 9, 52      зерно после:   774566259
    /// зерно       12345, граней 255: 40, 149, 126, 97, 128, 102, 254, 43, 144, 232
    /// </code>
    /// </remarks>
    public sealed class RandomGenerator
    {
        /// <summary>
        /// Шаг зерна. Нечётный, поэтому зерно обходит все значения int и повторяется только через 2^32 бросков.
        /// </summary>
        private const uint SeedStep = 0x9E3779B9;

        /// <summary>Ключ владельца зерна. Наружу не выдаётся: зерно меняет только сам генератор.</summary>
        private readonly object _key = new();

        private IntData _seed;

        /// <summary>
        /// Начать ряд с непредсказуемого зерна.
        /// </summary>
        /// <returns>Текущее зерно под замком генератора, см. <see cref="Init(int)"/></returns>
        public IntData Init() => Init(Guid.NewGuid().GetHashCode());

        /// <summary>
        /// Начать ряд с указанного зерна или продолжить его с сохранённого.
        /// Каждый вызов создаёт новый контейнер, прежний больше не меняется.
        /// </summary>
        /// <param name="seed">Зерно, допустимо любое значение</param>
        /// <returns>
        /// Текущее зерно под замком генератора. Контейнер живой: меняется с каждым броском,
        /// поэтому для фиксации момента сохраняется его значение, а не ссылка.
        /// </returns>
        public IntData Init(int seed) => _seed = new IntData(seed, _key);

        /// <summary>
        /// Бросок: следующее число ряда. Зерно делает ровно один шаг при любом числе граней.
        /// </summary>
        /// <param name="n">Число граней, от 1 до 255</param>
        /// <returns>Число от 1 до <paramref name="n"/> включительно</returns>
        /// <exception cref="InvalidOperationException">Генератор не запущен через Init</exception>
        /// <exception cref="ArgumentOutOfRangeException">Число граней — ноль</exception>
        public byte Next(byte n)
        {
            if (_seed == null)
                throw new InvalidOperationException("RandomGenerator: roll before Init.");
            if (n == 0)
                throw new ArgumentOutOfRangeException(nameof(n), "RandomGenerator: number of sides must be from 1 to 255.");

            unchecked
            {
                var seed = (uint)_seed.Value + SeedStep;
                // Результат вычисляется до записи зерна: подписчик зерна может бросить прямо из оповещения.
                var result = (byte)(1 + Mix(seed) % n);
                _seed.Set((int)seed, _key);
                return result;
            }
        }

        /// <summary>Перемешивание бит: соседние зёрна дают несвязанные числа.</summary>
        private static uint Mix(uint z)
        {
            unchecked
            {
                z = (z ^ (z >> 16)) * 0x85EBCA6B;
                z = (z ^ (z >> 13)) * 0xC2B2AE35;
                return z ^ (z >> 16);
            }
        }
    }
}
