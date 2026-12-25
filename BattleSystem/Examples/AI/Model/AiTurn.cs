using System.Threading;
using Vortex.BattleSystem.Examples.Battle.Turns;
using Vortex.BattleSystem.Examples.Pawn.Model;
using Vortex.Sdk.Core.GameCore;

namespace Vortex.BattleSystem.Examples.AI.Model
{
    /// <summary>
    /// Ход, который ведёт ИИ: чей он, его ключ и чего сейчас ждут. Пишет только контроллер хода ИИ; в сохранение не
    /// входит.
    /// </summary>
    internal sealed class AiTurn
    {
        /// <summary>Ход в начале: ждёт предрасчёты</summary>
        /// <param name="pawn">Ходящая пешка</param>
        /// <param name="key">Ключ хода</param>
        internal AiTurn(ExamplePawn pawn, TurnKey key)
        {
            Pawn = pawn;
            Key = key;
        }

        /// <summary>Ходящая пешка</summary>
        internal ExamplePawn Pawn { get; }

        /// <summary>Ключ хода из его начала: по нему ход завершают</summary>
        internal TurnKey Key { get; }

        /// <summary>Пауза перед действием; null — паузы нет</summary>
        internal GameTimer Pause { get; set; }

        /// <summary>Срыв текущего шага: паузы, решения и проб; null — ждут предрасчёты</summary>
        internal CancellationTokenSource Step { get; set; }
    }
}
