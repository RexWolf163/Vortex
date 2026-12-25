namespace Vortex.BattleSystem.Examples.BattleUi.View
{
    /// <summary>
    /// Состояние анимации пешки противника (<see cref="EnemyPawnView"/>) — номер состояния свитчера.
    /// Разовые состояния (все, кроме Hidden, Idle и Knockout) завершаются вызовом <see cref="EnemyPawnView.CompleteAnimation"/>,
    /// после чего пешка возвращается в покой: Idle, у бойца в нокауте — Knockout (после Disappear — в Hidden)
    /// </summary>
    public enum EnemyPawnState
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
        /// Ожидание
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
        /// Ожидание удара — зеркало состояний пешки игрока (общий свитчер состояний); пешка противника его не запрашивает
        /// </summary>
        Ready,
    }
}
