using System;
using System.Collections.Generic;
using System.Threading;
using Vortex.Core.Extensions.LogicExtensions;
using Vortex.Core.ImpactWaveSystem.Bus;
using Vortex.Core.ImpactWaveSystem.Model;
using Vortex.Core.ImpactWaveSystem.Model.Enums;

namespace Vortex.BattleSystem.ImpactRules.Model
{
    /// <summary>
    /// Действие — единица применения воздействий: корень, поставленный командой вне логик, и все корни, поставленные из
    /// логик его кадров или с переданной цепочкой его корня. Держит учёт своих идущих корней и наборы счётчиков пешек —
    /// тематические события за действие. Снаружи видны первый корень, вид расчёта, признаки «завершено» и «испорчено» и
    /// событие завершения, у пробы — ещё отмена и журналы корней; счётчики читают логики внутри кадров через помощник
    /// основы.
    /// </summary>
    /// <remarks>
    /// Действие завершено, когда все его корни выдали лог и их делегаты отработали; после этого корней не принимает,
    /// наборы счётчиков сняты с пешек. При сбое корня (исключение логики) делегата нет — действие навсегда остаётся
    /// «идёт». Так же навсегда «идёт» боевое действие, если исключение бросили продолжение или подписчик его корня. Подписка
    /// после завершения не принимается: сначала проверить <see cref="IsCompleted"/>. Проба — действие вида
    /// <see cref="CalculationKind.Preview"/>: считается в слотах превью, настоящих значений не меняет. Боевой корень,
    /// поставленный снаружи, отменяет её. Завершение приходит и у отменённой, и у сорванной исключением продолжения; не
    /// приходит только при сбое корня. Итог есть у завершённой пробы, если она не отменена и не испорчена.
    /// </remarks>
    public sealed class BattleAction
    {
        private readonly CancellationTokenSource _cancellation;
        private readonly List<ImpactRootLog> _previewLogs = new();
        private Action<BattleAction> _completed;
        private Action<BattleAction> _completedInside;

        /// <summary>Действие без корней</summary>
        /// <param name="kind">Вид расчёта — один на все корни и кадры действия</param>
        internal BattleAction(CalculationKind kind)
        {
            Kind = kind;
            if (kind == CalculationKind.Preview)
                _cancellation = new CancellationTokenSource();
            PreviewLogs = _previewLogs.AsReadOnly();
        }

        /// <summary>Вид расчёта — один на все корни и кадры действия</summary>
        public CalculationKind Kind { get; }

        /// <summary>
        /// Проба отменена: итога у неё нет, новых корней она не принимает. Боевое действие не отменяется. Судить об отмене
        /// по статусу корня нельзя: отменённый после последнего кадра корень завершён штатно
        /// </summary>
        public bool IsCancelled => _cancellation is { IsCancellationRequested: true };

        /// <summary>
        /// Действие испорчено, его расчёт неполон. У боя и у пробы — корень упёрся в предел волны: ширины, глубины или числа
        /// кадров; продолжение этого корня признак уже видит. Только у пробы — ещё запрос отклонён пределом цепочки
        /// подписей, исключение бросили продолжение, подписчик корня или подписчик завершения изнутри пробы, снят сбой
        /// расчёта (до снятия — «нет», о сбое говорит <see cref="ImpactWaveBus.IsFaulted"/>). Причину конца сначала искать
        /// здесь: испорченная проба бывает ещё и отменена
        /// </summary>
        /// <remarks>
        /// Остальные корни испорченного действия считаются дальше, завершение приходит как обычно: что делать с неполным
        /// боем, решает потребитель. Предел цепочки боевое действие не портит: об отказе вызвавший команду узнаёт сразу, а
        /// циклы «факт → подписчик → корень» он в бою обрывает штатно
        /// </remarks>
        public bool IsBroken { get; private set; }

        /// <summary>
        /// Журналы корней пробы в порядке делегатов — кадры с их журналами и статус каждого корня; у боевого действия
        /// пусто. Полон в завершении действия
        /// </summary>
        public IReadOnlyList<ImpactRootLog> PreviewLogs { get; }

        /// <summary>Токен отмены корней действия; у боевого — пустой</summary>
        internal CancellationToken CancellationToken => _cancellation?.Token ?? CancellationToken.None;

        /// <summary>Первый корень действия; задаёт только сборка метаданных</summary>
        public RootView FirstRoot { get; internal set; }

        /// <summary>Действие завершено: все его корни прошли делегат</summary>
        public bool IsCompleted { get; private set; }

        /// <summary>Действие завершено — один раз; после рассылки подписчики отпускаются</summary>
        /// <remarks>
        /// <para>Приходит вне логик, из делегата последнего корня. Исключения подписчиков основа не изолирует (громкий
        /// отказ): живучесть подписчиков — их ответственность.</para>
        /// <para>Подписка на пробу, сделанная изнутри неё (в кадре, продолжении или «корень завершён» её корня), — часть
        /// этой пробы: такие подписчики вызываются первыми и в области превью, боевой корень и новая проба оттуда
        /// отклоняются. Исключение каждого из них — ошибка в лог, проба испорчена, остальные вызываются. Кому из
        /// завершения нужны бой или следующая проба — подписывается сразу после команды, снаружи.</para>
        /// <para>Итог пробы снимает один внешний подписчик и до постановки следующей пробы: она сбрасывает слоты сразу, и
        /// подписчики после него прочтут уже сброшенные.</para>
        /// </remarks>
        public event Action<BattleAction> OnCompleted
        {
            add
            {
                if (IsCompleted)
                    return;

                if (Kind == CalculationKind.Preview && ImpactWaveBus.IsPreviewRead)
                    _completedInside += value;
                else
                    _completed += value;
            }
            remove
            {
                var inside = _completedInside;
                _completedInside -= value;
                if (ReferenceEquals(inside, _completedInside))
                    _completed -= value;
            }
        }

        /// <summary>Поставленные и ещё не прошедшие делегат корни действия; пишет только основа</summary>
        internal int RunningRoots { get; set; }

        /// <summary>Наборы счётчиков пешек: пешка → набор (по ссылке); пишет только основа</summary>
        internal Dictionary<BasePawn, PawnActionCounters> Counters { get; } =
            new Dictionary<BasePawn, PawnActionCounters>(ReferenceEqualityComparer.Instance);

        /// <summary>
        /// Отменить пробу; повторно — ничего. Идущий корень прервётся на границе кадров, ожидающие снимутся из очереди
        /// </summary>
        internal void Cancel()
        {
            if (_cancellation == null)
                throw new InvalidOperationException("Боевое действие не отменяется.");

            _cancellation.Cancel();
        }

        /// <summary>Отметить действие испорченным; повторно — ничего. Корней не отменяет</summary>
        internal void Break() => IsBroken = true;

        /// <summary>Дописать журнал корня пробы</summary>
        internal void AddPreviewLog(ImpactRootLog log) => _previewLogs.Add(log);

        /// <summary>Отметить завершение — один раз</summary>
        internal void Complete()
        {
            if (IsCompleted)
                throw new InvalidOperationException("Действие уже завершено.");

            IsCompleted = true;
        }

        /// <summary>
        /// Забрать подписчиков завершения, подписавшихся изнутри пробы; null — таких нет. Вызывает их основа, до
        /// <see cref="CallOnCompleted"/>
        /// </summary>
        internal Action<BattleAction> TakeInsideSubscribers()
        {
            var completed = _completedInside;
            _completedInside = null;
            return completed;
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
