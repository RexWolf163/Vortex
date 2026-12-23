using System;
using Vortex.Core.ImpactWaveSystem.Model.Enums;

namespace Vortex.BattleSystem.ImpactRules.Model
{
    /// <summary>
    /// Ссылка на корень, поставленный в расчёт: метаданные корня (только чтение), признак завершения, статус корня
    /// ImpactWave и событие завершения. Логика получает её изнутри кадра (вход капсулы и реакции), вызвавший — из
    /// команды постановки корня; периферия держит её сколько нужно и может передать метаданные корня или их часть в
    /// новый корень — корректность такой передачи на ней.
    /// </summary>
    /// <remarks>
    /// Корень не завершается до возврата из команды постановки: подписка сразу после команды успевает. Подписка после
    /// завершения не принимается и не вызывается: сначала проверить <see cref="IsCompleted"/>. При сбое корня
    /// (исключение логики) корень не завершается — ссылка навсегда остаётся «идёт»; при исключении продолжения
    /// вызывающего рассылки нет (громкий отказ).
    /// </remarks>
    public sealed class RootView
    {
        private Action<RootView> _completed;

        internal RootView(CallMetadata metadata, BattleAction action)
        {
            Metadata = metadata;
            Action = action;
        }

        /// <summary>Метаданные корневого кадра</summary>
        public CallMetadata Metadata { get; }

        /// <summary>
        /// Действие корня — только чтение: признак «завершено», событие завершения, первый корень. Счётчиков действия здесь
        /// нет: их читают только логики внутри кадров
        /// </summary>
        public BattleAction Action { get; }

        /// <summary>Корень завершён: делегат основы отработал</summary>
        public bool IsCompleted { get; private set; }

        /// <summary>Статус корня ImpactWave; значим только после завершения</summary>
        public RootStatus Status { get; private set; }

        /// <summary>
        /// Корень завершён — один раз; после рассылки подписчики отпускаются
        /// </summary>
        /// <remarks>
        /// Приходит вне логик: команда пешки из обработчика начинает новую цепочку подписей; цепочку этого корня
        /// передают явно (<see cref="RootInheritance"/> из <see cref="Metadata"/>). Исключения подписчиков основа не
        /// изолирует (громкий отказ): живучесть подписчиков — их ответственность, слой живучести — выше расчёта.
        /// </remarks>
        public event Action<RootView> OnCompleted
        {
            add
            {
                if (!IsCompleted)
                    _completed += value;
            }
            remove => _completed -= value;
        }

        /// <summary>Отметить завершение со статусом корня — один раз; статус «не присвоен» недопустим</summary>
        /// <param name="status">Статус корня ImpactWave</param>
        internal void Complete(RootStatus status)
        {
            if (IsCompleted)
                throw new InvalidOperationException("Корень уже завершён.");
            if (status == RootStatus.None)
                throw new ArgumentException("Завершение корня без статуса.", nameof(status));

            Status = status;
            IsCompleted = true;
        }

        /// <summary>Разослать завершение и отпустить подписчиков; вызывает контроллер основы после <see cref="Complete"/></summary>
        internal void CallOnCompleted()
        {
            if (!IsCompleted)
                throw new InvalidOperationException("Рассылка завершения до завершения корня.");

            var completed = _completed;
            _completed = null;
            completed?.Invoke(this);
        }
    }
}
