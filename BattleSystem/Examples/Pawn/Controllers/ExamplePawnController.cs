using System.Collections.Generic;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.BattleSystem.Examples.Pawn.Model.Enums;

namespace Vortex.BattleSystem.Examples.Pawn.Controllers
{
    /// <summary>
    /// Контроллер сеттеров боевой пешки: единственный путь записи стадии, положения и значений в моменте. Решений о том,
    /// что записать, не принимает и значения не проверяет — это дело вызывающего.
    /// </summary>
    public static class ExamplePawnController
    {
        /// <summary>
        /// Записать стадию жизни. Вызывают только операции создания и подготовки пакета Pawn; переход проверяет сама
        /// операция
        /// </summary>
        /// <param name="pawn">Пешка</param>
        /// <param name="lifecycle">Новая стадия</param>
        internal static void SetLifecycle(this ExamplePawn pawn, PawnLifecycle lifecycle) => pawn.Lifecycle = lifecycle;

        /// <summary>
        /// Записать боевое положение без рассылки. Вызывает только пересчёт положения пакета Pawn: он сравнивает новое
        /// положение с прежним и после записи сам поднимает <see cref="ExamplePawn.CallOnPositionChanged"/>
        /// </summary>
        /// <param name="pawn">Пешка</param>
        /// <param name="position">Новое положение</param>
        internal static void SetPosition(this ExamplePawn pawn, PawnPosition position) => pawn.Position = position;

        /// <summary>
        /// Записать значение в моменте — свободный параметр пешки для логик владельца механики (способностей). Пишется
        /// мимо ImpactWave и в любой момент, в том числе внутри кадра: волна это значение не видит и не защищает. Своего
        /// значения у пробы нет: запись из неё настоящая, поэтому логика в пробе сюда не пишет. Итог параметра для
        /// способности — игровое значение плюс значение в моменте; вне способности значение — 0, иначе снятие состояния
        /// откажет. Значение не толкуется.
        /// </summary>
        /// <remarks>
        /// Внутри сборки Pawn вызов <c>pawn.SetMoment(…)</c> попадает в одноимённый внутренний метод модели, а не сюда;
        /// поведение у них одно и то же.
        /// </remarks>
        /// <param name="pawn">Пешка</param>
        /// <param name="key">Ключ: attack, ability, luck или speed</param>
        /// <param name="value">Значение ×100</param>
        /// <exception cref="KeyNotFoundException">У ключа нет значения в моменте</exception>
        public static void SetMoment(this ExamplePawn pawn, string key, long value) => pawn.SetMoment(key, value);
    }
}
