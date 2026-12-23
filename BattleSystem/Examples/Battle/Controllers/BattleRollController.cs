using System;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Examples.Battle.Model;
using Vortex.BattleSystem.Examples.Battle.Model.Enums;
using Vortex.Core.ImpactWaveSystem.Bus;

namespace Vortex.BattleSystem.Examples.Battle.Controllers
{
    /// <summary>
    /// Броски боя: запуск логики броска по режиму случайности и допуск броска. Результат, зерно и журнал — дело логики
    /// броска; здесь только выбор зерна, хранение модели и отказ недопустимому броску.
    /// </summary>
    internal static class BattleRollController
    {
        /// <summary>Запуск бросков нового боя: журнал пуст, зерно — новое или отладочное</summary>
        internal static void StartNew()
        {
            var config = BattleConfigController.Get();
            var journal = Array.Empty<RollRecord>();
            Accept(config.RandomMode == BattleRandomMode.Debug
                ? config.RollLogic.Init(config.DebugSeed, journal)
                : config.RollLogic.Init(journal), config.RandomMode, "новый бой");
        }

        /// <summary>
        /// Запуск бросков загруженного боя: журнал снимка, зерно — новое в обычном режиме, иначе из снимка
        /// </summary>
        /// <param name="snapshot">Загруженный снимок</param>
        internal static void StartLoaded(BattleSnapshot snapshot)
        {
            var config = BattleConfigController.Get();
            Accept(config.RandomMode == BattleRandomMode.Normal
                ? config.RollLogic.Init(snapshot.Journal)
                : config.RollLogic.Init(snapshot.Seed, snapshot.Journal), config.RandomMode, "загрузка");
        }

        /// <summary>
        /// Бросок логикой броска из настроек. Допустим, когда броски запущены и вызов не из рассылки событий боя и не
        /// изнутри пробы: подписчики — показ и журнал — и проба сдвинули бы ряд бросков
        /// </summary>
        /// <param name="input">Вход; смысл чисел — в описании логики броска</param>
        /// <returns>Результат броска</returns>
        /// <exception cref="InvalidOperationException">
        /// Броски не запущены, вызов из рассылки событий боя или изнутри пробы
        /// </exception>
        internal static byte Roll(ReadOnlySpan<byte> input)
        {
            if (BattleController.Data.Rolls == null)
                throw new InvalidOperationException("Бросок отклонён: броски боя не запущены.");
            if (BattleBus.IsNotifying)
                throw new InvalidOperationException("Бросок отклонён: вызов из рассылки событий боя.");
            if (ImpactWaveBus.IsPreviewRead)
                throw new InvalidOperationException(
                    $"Бросок {nameof(BattleBus)}.{nameof(BattleBus.Roll)} отклонён: вызов изнутри пробы (открыта область " +
                    "превью) — случай в ней не разыгрывается.");
            return BattleConfigController.Get().RollLogic.Roll(input);
        }

        private static void Accept(RollData rolls, BattleRandomMode mode, string reason)
        {
            if (rolls == null)
                throw new InvalidOperationException("Логика броска не вернула модель бросков.");

            BattleController.Data.SetRolls(rolls);
            BattleTools.Info($"Броски боя запущены ({reason}): режим {mode}, зерно {rolls.Seed.Value}.");
        }
    }
}
