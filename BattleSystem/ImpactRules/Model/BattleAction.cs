using System;
using System.Collections.Generic;
using Vortex.BattleSystem.ImpactRules.Model.Enums;
using Vortex.Core.Extensions.LogicExtensions;
using Vortex.Core.ImpactWaveSystem.Bus;
using Vortex.Core.ImpactWaveSystem.Model;

namespace Vortex.BattleSystem.ImpactRules.Model
{
    /// <summary>
    /// Действие — единица применения воздействий: корень, поставленный командой вне логик, и все корни, поставленные из
    /// логик его кадров или с переданной цепочкой его корня. Держит учёт своих идущих корней и наборы счётчиков пешек —
    /// тематические события за действие. Снаружи видны первый корень, вид расчёта, признаки «завершено», «испорчено» и
    /// «отменено», журналы корней и событие завершения; счётчики читают логики внутри кадров через помощник основы.
    /// </summary>
    /// <remarks>
    /// Действие завершено, когда все его корни выдали лог и их делегаты отработали; после этого корней не принимает,
    /// наборы счётчиков сняты с пешек. При сбое корня (исключение логики) делегата нет — действие навсегда остаётся
    /// «идёт». Так же навсегда «идёт» боевое действие, если исключение бросили продолжение или подписчик его корня. Подписка
    /// после завершения не принимается: сначала проверить <see cref="IsCompleted"/>.
    /// <para>Действие превью — созданное при поднятом <see cref="ImpactWaveBus.IsPreview"/>: считается в слотах превью,
    /// настоящих значений не меняет. Опускание признака отменяет его. Завершение приходит и у отменённого, и у сорванного
    /// исключением продолжения; не приходит только при сбое корня. Итог есть у завершённого действия, если оно не
    /// отменено и не испорчено.</para>
    /// <para>Завершённое действие не хранят: нужное забирают в <see cref="OnCompleted"/>. Вместе с действием живут
    /// журналы всех его корней.</para>
    /// </remarks>
    public sealed class BattleAction
    {
        private readonly List<ImpactRootLog> _rootLogs = new();
        private Action<BattleAction> _completed;

        /// <summary>Действие без корней</summary>
        /// <param name="kind">Вид расчёта — один на все корни и кадры действия</param>
        internal BattleAction(CalculationKind kind)
        {
            Kind = kind;
            RootLogs = _rootLogs.AsReadOnly();
        }

        /// <summary>Вид расчёта — один на все корни и кадры действия</summary>
        public CalculationKind Kind { get; }

        /// <summary>
        /// Действие превью отменено: признак превью опустили до конца рассылки <see cref="OnCompleted"/>. Итога нет, новых
        /// корней оно не принимает. Опустил признак подписчик рассылки — отменённым действие видят те, кто после него.
        /// Боевое действие не отменяется. Судить об отмене по статусу корня нельзя: признак можно опустить и из
        /// продолжения уже посчитанного корня
        /// </summary>
        public bool IsCancelled { get; private set; }

        /// <summary>
        /// Действие испорчено, его расчёт неполон. У боя и у превью — корень упёрся в предел волны: ширины, глубины или
        /// числа кадров; продолжение этого корня признак уже видит. Только у превью — ещё запрос отклонён пределом цепочки
        /// подписей, исключение бросили продолжение либо подписчик корня или неполным его отметила система выше основы.
        /// Причину конца сначала искать здесь: испорченное превью бывает ещё и отменено
        /// </summary>
        /// <remarks>
        /// Остальные корни испорченного действия считаются дальше, новые оно тоже принимает, завершение приходит как
        /// обычно: что делать с неполным расчётом, решает потребитель. Предел цепочки боевое действие не портит: об отказе
        /// вызвавший команду узнаёт сразу, а циклы «факт → подписчик → корень» он в бою обрывает штатно
        /// </remarks>
        public bool IsBroken { get; private set; }

        /// <summary>
        /// Журналы корней в порядке делегатов — кадры с их журналами и статус каждого корня. Полон в завершении действия
        /// </summary>
        public IReadOnlyList<ImpactRootLog> RootLogs { get; }

        /// <summary>Первый корень действия; задаёт только сборка метаданных</summary>
        public RootView FirstRoot { get; internal set; }

        /// <summary>Действие завершено: все его корни прошли делегат</summary>
        public bool IsCompleted { get; private set; }

        /// <summary>Действие завершено — один раз; после рассылки подписчики отпускаются</summary>
        /// <remarks>
        /// <para>Приходит вне логик, из делегата последнего корня. Исключения подписчиков основа не изолирует (громкий
        /// отказ): остальные подписчики завершения не получат, живучесть — ответственность подписчиков.</para>
        /// <para>Итог превью — <c>Value</c> полей и счётчиков — снимают здесь, до опускания признака: если признак опустил
        /// другой подписчик, <c>Value</c> уже настоящее. Поставить следующее действие отсюда можно; вид у него — по
        /// признаку.</para>
        /// </remarks>
        public event Action<BattleAction> OnCompleted
        {
            add
            {
                if (!IsCompleted)
                    _completed += value;
            }
            remove => _completed -= value;
        }

        /// <summary>Поставленные и ещё не прошедшие делегат корни действия; пишет только основа</summary>
        internal int RunningRoots { get; set; }

        /// <summary>
        /// Подписка на признак превью, по которой действие узнаёт об отмене; null — не подписано. Пишет только основа
        /// </summary>
        internal Action<bool> PreviewWatcher { get; set; }

        /// <summary>Наборы счётчиков пешек: пешка → набор (по ссылке); пишет только основа</summary>
        internal Dictionary<BasePawn, PawnActionCounters> Counters { get; } =
            new Dictionary<BasePawn, PawnActionCounters>(ReferenceEqualityComparer.Instance);

        /// <summary>Отметить действие превью отменённым; повторно — ничего. Корней не удаляет: это делает ImpactWave</summary>
        internal void Cancel()
        {
            if (Kind != CalculationKind.Preview)
                throw new InvalidOperationException("Боевое действие не отменяется.");

            IsCancelled = true;
        }

        /// <summary>Отметить действие испорченным; повторно — ничего. Корней не удаляет</summary>
        internal void Break() => IsBroken = true;

        /// <summary>Дописать журнал корня</summary>
        internal void AddRootLog(ImpactRootLog log) => _rootLogs.Add(log);

        /// <summary>Отметить завершение — один раз</summary>
        internal void Complete()
        {
            if (IsCompleted)
                throw new InvalidOperationException("Действие уже завершено.");

            IsCompleted = true;
        }

        /// <summary>Разослать завершение и отпустить подписчиков; вызывает основа после <see cref="Complete"/></summary>
        internal void CallOnCompleted()
        {
            if (!IsCompleted)
                throw new InvalidOperationException("Рассылка завершения до завершения действия.");

            var completed = _completed;
            _completed = null;
            completed?.Invoke(this);
        }
    }
}
