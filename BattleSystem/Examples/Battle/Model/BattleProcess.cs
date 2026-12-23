using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Vortex.BattleSystem.Examples.Battle.Model.Enums;
using Vortex.Core.ImpactWaveSystem.Bus;
using Vortex.Core.System.ProcessInfo;

namespace Vortex.BattleSystem.Examples.Battle.Model
{
    /// <summary>
    /// Процесс боя — работа, растянутая по кадрам и запускаемая через загрузчик: вид, данные процесса для показа хода
    /// (имя, прогресс, размер — по пешкам), признак остановки и общий внешний контур шагов. Шаги — у наследников.
    /// </summary>
    /// <remarks>
    /// Контур не выпускает исключений из <see cref="RunAsync"/>: исключение шагов и отмена токена загрузчиком, когда
    /// бой процесс не останавливал, уходят во вход боя в «Отказ», переданный при создании; остановленный процесс
    /// завершается тихо. Токен загрузчика общий для всех его запусков: любой чужой запуск во время процесса отменяет
    /// процесс боя — это захват загрузчика другой системой, бой его не предотвращает и останавливается. Один
    /// экземпляр — один запуск.
    /// </remarks>
    internal abstract class BattleProcess : IProcess
    {
        private readonly Action<string, Exception> _fail;

        /// <summary>Процесс заданного вида</summary>
        /// <param name="kind">Вид процесса</param>
        /// <param name="name">Имя процесса для показа хода</param>
        /// <param name="fail">Вход боя в «Отказ»: текст причины и исключение (может быть null)</param>
        protected BattleProcess(BattleProcessKind kind, string name, Action<string, Exception> fail)
        {
            Kind = kind;
            Data = new ProcessData(name);
            _fail = fail;
        }

        /// <summary>Вид процесса</summary>
        internal BattleProcessKind Kind { get; }

        /// <summary>Данные процесса для показа хода</summary>
        internal ProcessData Data { get; }

        /// <summary>
        /// Процесс остановлен: бой ушёл в «Отказ», выключен, снял или заменил процесс (в том числе по завершении
        /// процесса). Процесс завершает работу на ближайшей проверке без исключения и больше ничего не пишет;
        /// возобновления нет. Пишут вход в «Отказ», выключение боя и снятие процесса с модели
        /// </summary>
        internal bool IsPaused { get; set; }

        /// <summary>Данные процесса для загрузчика</summary>
        public ProcessData GetProcessInfo() => Data;

        /// <summary>
        /// Внешний контур: шаги наследника; исключение шагов или отмена токена без остановки боем — «Отказ»
        /// </summary>
        /// <param name="cancellationToken">Отмена процесса загрузчиком</param>
        public async UniTask RunAsync(CancellationToken cancellationToken)
        {
            try
            {
                await RunStepsAsync(cancellationToken);
            }
            catch (Exception exception)
            {
                if (!IsPaused)
                    _fail("процесс боя прерван исключением", exception);
                else
                    BattleTools.Error($"Остановленный процесс боя «{Data.Name}» бросил исключение: {exception}");
                return;
            }

            if (cancellationToken.IsCancellationRequested && !IsPaused)
                _fail("процесс прерван загрузчиком", null);
        }

        /// <summary>Процессов, которые должны завершиться раньше этого, нет</summary>
        public Type[] WaitingFor() => Array.Empty<Type>();

        /// <summary>
        /// Шаги процесса. После каждого ожидания и каждого вызова чужого кода шаг проверяет остановку и при ней
        /// возвращается, ничего не записав
        /// </summary>
        /// <param name="cancellationToken">Отмена процесса загрузчиком</param>
        protected abstract UniTask RunStepsAsync(CancellationToken cancellationToken);

        /// <summary>Вход боя в «Отказ» от имени процесса</summary>
        /// <param name="text">Текст причины</param>
        /// <param name="exception">Исключение; null — нет</param>
        protected void Fail(string text, Exception exception) => _fail(text, exception);

        /// <summary>
        /// Ждать простоя ImpactWave и следующего кадра; если к этому кадру ImpactWave снова занят — ждать снова
        /// </summary>
        /// <param name="cancellationToken">Отмена процесса загрузчиком</param>
        /// <returns>Продолжать: true; процесс остановлен или отменён — false</returns>
        protected async UniTask<bool> WaitIdleAndFrameAsync(CancellationToken cancellationToken)
        {
            while (true)
            {
                if (await UniTask.WaitUntil(() => !ImpactWaveBus.IsBusy || IsPaused,
                        cancellationToken: cancellationToken).SuppressCancellationThrow())
                    return false;
                if (!await WaitFrameAsync(cancellationToken))
                    return false;
                if (!ImpactWaveBus.IsBusy)
                    return true;
            }
        }

        /// <summary>Ждать следующего кадра</summary>
        /// <param name="cancellationToken">Отмена процесса загрузчиком</param>
        /// <returns>Продолжать: true; процесс остановлен или отменён — false</returns>
        protected async UniTask<bool> WaitFrameAsync(CancellationToken cancellationToken)
        {
            if (IsPaused || await UniTask.NextFrame(cancellationToken).SuppressCancellationThrow())
                return false;
            return !IsPaused;
        }
    }
}
