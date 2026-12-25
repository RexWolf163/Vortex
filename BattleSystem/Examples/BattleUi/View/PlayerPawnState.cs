namespace Vortex.BattleSystem.Examples.BattleUi.View
{
    /// <summary>
    /// Состояние анимации пешки игрока (<see cref="PlayerPawnView"/>) — номер состояния свитчера.
    /// Разовые состояния (все, кроме Hidden и состояний покоя — Idle, Active, Ready, Knockout) завершаются вызовом
    /// <see cref="PlayerPawnView.CompleteAnimation"/>, после чего пешка возвращается в покой: у бойца в нокауте — Knockout,
    /// у цели удара — Ready, у ходящего бойца — Active, иначе Idle (после Disappear — в Hidden)
    /// </summary>
    public enum PlayerPawnState
    {
        /// <summary>
        /// Пешка ещё не появилась на поле
        /// </summary>
        Hidden,

        /// <summary>
        /// Появление на поле (разовое, затем Idle)
        /// </summary>
        Appear,

        /// <summary>
        /// Ожидание: покой пешки, которая не ходит и не выведена целью (например, удерживается в Slot 1 в ход противника)
        /// </summary>
        Idle,

        /// <summary>
        /// Атака — применение способности (разовое, затем Idle)
        /// </summary>
        Attack,

        /// <summary>
        /// Получение урона (разовое, затем Idle)
        /// </summary>
        Damaged,

        /// <summary>
        /// Удар без урона: HP не изменилось (разовое, затем Idle)
        /// </summary>
        NoDamage,

        /// <summary>
        /// Уклонение (разовое, затем Idle)
        /// </summary>
        Dodge,

        /// <summary>
        /// Получение лечения (разовое, затем Idle)
        /// </summary>
        Healed,

        /// <summary>
        /// Нокаут: удар добил бойца. Состояние покоя, пока HP 0 и меньше (как Idle, пешка остаётся в нём)
        /// </summary>
        Knockout,

        /// <summary>
        /// Скрытие — пешка уходит с поля (разовое, затем Hidden)
        /// </summary>
        Disappear,

        /// <summary>
        /// Повышение сопротивления без изменения HP (разовое, затем Idle)
        /// </summary>
        Resisted,

        /// <summary>
        /// Эффект без своего типа без изменения HP: бафф, дебафф, благословение (разовое, затем Idle)
        /// </summary>
        Affected,

        /// <summary>
        /// Ожидание удара: покой пешки, выведенной целью (вместо Idle и Active). Стала ходящей — покой Active
        /// </summary>
        Ready,

        /// <summary>
        /// Свой ход: покой пешки ходящего бойца (он в фокусе) вместо Idle. Ход перешёл к другому бойцу — покой Idle
        /// </summary>
        Active,
    }
}
