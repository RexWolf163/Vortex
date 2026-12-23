namespace Vortex.BattleSystem.Examples.Battle.Turns
{
    /// <summary>
    /// Ключ хода: свой объект у каждого хода, сравнивается по ссылке. По нему заявка конца хода отличает свой ход от
    /// следующего хода той же пешки.
    /// </summary>
    /// <remarks>
    /// Выдаёт очередь ходов, читают из <see cref="ICurrentTurn.Key"/>. Данных в нём нет, в сохранение он не входит:
    /// восстановленный ход получает новый ключ. Часть очереди ходов в сборке боя (asmref из пакета TurnFlow).
    /// </remarks>
    public sealed class TurnKey
    {
    }
}
