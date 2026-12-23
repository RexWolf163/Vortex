using System;
using Vortex.BattleSystem.ImpactRules.Model;
using Vortex.Core.ImpactWaveSystem.Model.Enums;

namespace Vortex.BattleSystem.Traits.Model
{
    /// <summary>
    /// Запуск способности — итог одного вызова запуска для вызывающего: способность, владелец, исход, ключ причины
    /// отклонения и оповещение «окончен». Одновременные запуски одной способности различаются только этим объектом.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Создаёт и возвращает исполнитель на каждый вызов запуска, в том числе отклонённый — уже оконченным. Исход
    /// пишет только исполнитель; остальные читают исход и подписываются на <see cref="OnFinished"/>.</item>
    /// <item>«Окончен» — любой конечный исход (<see cref="LaunchOutcome.Rejected"/>, <see cref="LaunchOutcome.Completed"/>,
    /// <see cref="LaunchOutcome.Interrupted"/>, <see cref="LaunchOutcome.Aborted"/>,
    /// <see cref="LaunchOutcome.Cancelled"/>); «завершён» — только <see cref="LaunchOutcome.Completed"/>.</item>
    /// <item>Подписка на оконченный запуск не принимается и не вызывается: сначала проверить <see cref="IsFinished"/>.
    /// При сбое корня действия запуска (исключение логики — в том числе чужой логики или другого запуска того же
    /// действия) запуск навсегда «идёт».</item>
    /// <item>Контекста запуска, целей, корней и данных спрашивающего здесь нет: их читает план (<see cref="LaunchContext"/>).
    /// Команды отмены нет: боевой запуск не отменяется, пробу отменяет боевой корень (правило основы).</item>
    /// <item>Проба (<see cref="Kind"/>) — тот же план и те же проверки, расчёт в слотах превью, событий шины нет. Итог
    /// читают в <see cref="OnFinished"/>, до постановки следующей пробы: после первого шага любой исход пробы ставится по
    /// завершении её действия. Запуск, поставленный логикой изнутри пробы, — часть этой пробы: его «окончен» приходит в
    /// области превью, раньше внешнего; боевые команды и новые пробы оттуда отклоняются ошибкой в лог, а исключение
    /// обработчика портит всю пробу.</item>
    /// </list>
    /// </remarks>
    public sealed class AbilityLaunch
    {
        private Action<AbilityLaunch> _finished;

        /// <summary>Новый запуск в исходе «идёт»</summary>
        /// <param name="ability">Способность; null — <see cref="ArgumentNullException"/></param>
        /// <param name="kind">Вид расчёта</param>
        internal AbilityLaunch(TraitInstance ability, CalculationKind kind)
        {
            Ability = ability ?? throw new ArgumentNullException(nameof(ability));
            Kind = kind;
        }

        /// <summary>Способность</summary>
        public TraitInstance Ability { get; }

        /// <summary>Вид расчёта запуска: бой или проба</summary>
        public CalculationKind Kind { get; }

        /// <summary>
        /// Исход, с которым запуск-проба дождётся завершения действия; до ответа плана «конец» — «оборван»: без ответа числа
        /// неполны. Пишет только исполнитель; у боевого запуска не используется
        /// </summary>
        internal LaunchOutcome PlannedOutcome { get; set; } = LaunchOutcome.Aborted;

        /// <summary>
        /// Действие шагов запуска; null — шагов не было (отклонён, оборван до первого шага или план сразу ответил «конец»):
        /// у такой пробы итога в слотах нет, там числа прошлой. При запуске из логики — действие логики-инициатора
        /// </summary>
        public BattleAction Action { get; internal set; }

        /// <summary>Владелец способности</summary>
        public BasePawn Owner => Ability.Owner;

        /// <summary>Исход запуска</summary>
        public LaunchOutcome Outcome { get; private set; }

        /// <summary>
        /// Ключ причины отклонения: ключ пакета (<see cref="LaunchRejectReasons"/>) или ответа проверки запуска; у прочих
        /// исходов — null
        /// </summary>
        public string ReasonKey { get; private set; }

        /// <summary>Запуск окончен: исход конечный</summary>
        public bool IsFinished => Outcome != LaunchOutcome.Running;

        /// <summary>
        /// Запуск окончен — один раз, раньше события шины; после рассылки подписчики отпускаются
        /// </summary>
        /// <remarks>
        /// Исключения подписчиков не изолируются (громкий отказ): событие шины после такого исключения не рассылается. До
        /// возврата из запуска — уходит вызывающему; в продолжении шага — в общий обработчик необработанных исключений;
        /// в рассылке завершения действия — обрывает рассылку остальным подписчикам действия (правило основы), и другие
        /// запуски того же действия остаются навсегда «идёт». Живучесть подписчиков — забота потребителя событий.
        /// </remarks>
        public event Action<AbilityLaunch> OnFinished
        {
            add
            {
                if (!IsFinished)
                    _finished += value;
            }
            remove => _finished -= value;
        }

        /// <summary>
        /// Поставить конечный исход — один раз; ключ причины — только у отклонения и непустой
        /// </summary>
        /// <param name="outcome">Конечный исход</param>
        /// <param name="reasonKey">Ключ причины отклонения</param>
        internal void Finish(LaunchOutcome outcome, string reasonKey = null)
        {
            if (IsFinished)
                throw new InvalidOperationException("Запуск уже окончен.");
            if (outcome == LaunchOutcome.Running)
                throw new ArgumentException("Конечный исход запуска не может быть «идёт».", nameof(outcome));
            if ((outcome == LaunchOutcome.Rejected) == string.IsNullOrEmpty(reasonKey))
                throw new ArgumentException("Ключ причины задаётся только у отклонения и не пуст.", nameof(reasonKey));

            ReasonKey = reasonKey;
            Outcome = outcome;
        }

        /// <summary>Разослать «окончен» и отпустить подписчиков; вызывает исполнитель после <see cref="Finish"/></summary>
        internal void CallOnFinished()
        {
            if (!IsFinished)
                throw new InvalidOperationException("Рассылка окончания до конечного исхода запуска.");

            var finished = _finished;
            _finished = null;
            finished?.Invoke(this);
        }
    }
}
