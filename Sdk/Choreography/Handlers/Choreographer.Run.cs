using System;
using UnityEngine;
using Vortex.Core.LoggerSystem.Bus;
using Vortex.Core.LoggerSystem.Model;
using Vortex.Sdk.Choreography.Abstractions;
using Vortex.Sdk.Choreography.Controllers;
using Vortex.Sdk.Choreography.Model;
using Vortex.Unity.AppSystem.System.TimeSystem;

namespace Vortex.Sdk.Choreography.Handlers
{
    /// <summary>
    /// Прогон хореографа: команда через политику, запуск в волне «команда», вход в точку, сбор времени точки,
    /// завершение этапов осей, переход в волне «этап», закрытие цепочки, останов.
    /// </summary>
    /// <remarks>
    /// Вход в точку держит готовность стражем <c>_entryGuard</c>: сигналы завершения этапа во время входа пишутся
    /// сразу, переход ставится только после входа (проверка <c>Count == 0</c> после отпуска стража). После каждой оси
    /// проверяется, идёт ли прогон: останов изнутри обрывает вход.
    /// Время точки: сеттеры объявляют его синхронно в своём <c>Set</c> (контракт сеттера); хореограф принимает
    /// объявления в прогоне, держит максимум этапа и публикует его в канал после входа всех осей — чтецы подписаны
    /// на канал. Вне прогона объявления игнорируются.
    /// Закрытие: сперва прогон (индексы −1, готовность очищена) и оси вне прогона, затем сигнал политике, затем
    /// событие <c>OnChainEnded</c> — команда подписчика из события не затирается отложенной командой политики.
    /// </remarks>
    public partial class Choreographer : IChoreographyAxisHost
    {
        /// <inheritdoc />
        IChoreographyTimeChannel IChoreographyAxisHost.TimeChannel => _channel;

        /// <inheritdoc />
        void IChoreographyAxisHost.OnAxisStageComplete(ChoreographyAxis axis) => OnAxisStageComplete(axis);

        /// <inheritdoc />
        void IChoreographyAxisHost.DeclareTime(float seconds) => DeclareTime(seconds);

        /// <inheritdoc />
        public void RunCommand(string command)
        {
            if (!_enabled)
            {
                Log.Print(LogLevel.Error, $"[Choreography] «{name}»: команда «{command}» на выключенном хореографе.",
                    this);
                return;
            }

            var chainIndex = FindChain(command);
            if (chainIndex < 0)
            {
                Log.Print(LogLevel.Error, $"[Choreography] «{name}»: неизвестная команда «{command}».", this);
                return;
            }

            // Цепочка без точек отсекается до политики: идущий прогон и отложенная команда не трогаются
            if (scheme.Chains[chainIndex].Points.Count == 0)
            {
                Log.Print(LogLevel.Error,
                    $"[Choreography] «{name}»: в цепочке «{command}» нет точек — команда отброшена.", this);
                return;
            }

            commandPolicy.OnCommand(chainIndex);
        }

        /// <inheritdoc />
        public void Stop()
        {
            TimeController.RemoveCall(_commandKey);
            var hadPending = _pendingChain >= 0;
            _pendingChain = -1;

            if (_run.ChainIndex >= 0)
                CloseRun(true);
            else if (hadPending)
                commandPolicy.OnChainEnded(true);
        }

        /// <summary>Делегат запуска для политики: запуск — в волне «команда», последний до волны побеждает.</summary>
        private void RequestLaunch(int chainIndex)
        {
            if (!_enabled)
            {
                Log.Print(LogLevel.Error,
                    $"[Choreography] «{name}»: запуск политикой на выключенном хореографе — отброшен.", this);
                return;
            }

            _pendingChain = chainIndex;
            TimeController.Accumulate(Launch, _commandKey);
        }

        /// <summary>
        /// Волна «команда»: снять переход «этап», закрыть идущую цепочку как прерванную, затем начать поставленную.
        /// Поставленная читается после закрытия: команда или останов из оповещения закрытия её заменяют или снимают.
        /// </summary>
        private void Launch()
        {
            TimeController.RemoveCall(_stageKey);
            if (_run.ChainIndex >= 0)
                CloseRun(true);

            var chainIndex = _pendingChain;
            _pendingChain = -1;
            TimeController.RemoveCall(_commandKey);
            if (chainIndex < 0)
                return;

            if (scheme.Chains[chainIndex].Points.Count == 0)
            {
                // Сюда доходит только запуск политикой по индексу в обход RunCommand (свой наследник политики)
                Log.Print(LogLevel.Error,
                    $"[Choreography] «{name}»: в цепочке «{scheme.Chains[chainIndex].Command}» нет точек.", this);
                // Запуск не начат — как снятый ожидающий запуск: сигнал политике без события (отложенная сбрасывается)
                commandPolicy.OnChainEnded(true);
                return;
            }

            EnterPoint(chainIndex, 0);
        }

        /// <summary>
        /// Вход в точку шага: позиция, открытие этапа (максимум времени сброшен, канал очищен), оси по порядку
        /// (каждая берёт готовность и переключает свитчер; повтор той же точки — перезапуск состояния; сеттеры
        /// объявляют время), публикация максимума в канал, отпуск стража.
        /// </summary>
        /// <remarks>
        /// После очистки канала и после каждой оси проверяется, идёт ли прогон: останов изнутри обрывает вход.
        /// Страж отпускается всегда (<c>finally</c>); переход ставится, только если прогон идёт.
        /// Максимум публикуется после входа всех осей: чтец оси, ещё стоящей в прежнем состоянии, не получает время
        /// нового этапа (его движение по замыслу продолжается после смены состояния). Чтецы нового этапа к этому
        /// моменту подписаны.
        /// Исключения подписчиков канала времени и подписчиков <c>StageComplete</c> оси — в лог, вход продолжается.
        /// Исключение, вылетевшее из входа оси (хук <c>OnEnterPoint</c>, мисконфиг; исключения элементов ловит сам
        /// свитчер), — в лог, вход продолжается по остальным осям. Сбойная ось, успевшая взять готовность, остаётся
        /// держателем, пока этап не завершит её клапан: ось взводит его до хука и переключения свитчера, поэтому
        /// исключение хука, свитчера или элемента состояния отсчёт не отменяет.
        /// </remarks>
        private void EnterPoint(int chainIndex, int step)
        {
            var point = scheme.Chains[chainIndex].Points[step];
            _run.SetPosition(chainIndex, step);
            _stageTime = ChoreographyTime.NotDeclared;
            WriteChannel(ChoreographyTime.NotDeclared);
            if (_run.ChainIndex < 0)
                return;
            MetricsBeginPoint();

            _run.LockReadiness(_entryGuard);
            _entering = true;
            try
            {
                foreach (var axis in axes)
                {
                    try
                    {
                        _run.LockReadiness(axis);
                        axis.Enter(point);
                    }
                    catch (Exception e)
                    {
                        Debug.LogException(e, axis);
                    }

                    if (_run.ChainIndex < 0)
                        return;
                }

                _entering = false;
                if (ChoreographyTime.IsDeclared(_stageTime))
                    WriteChannel(_stageTime);
            }
            finally
            {
                _entering = false;
                _run.UnlockReadiness(_entryGuard);
                if (_run.ChainIndex >= 0 && _run.Readiness.Count == 0)
                    TimeController.Accumulate(Next, _stageKey);
            }
        }

        /// <summary>
        /// Объявление времени от сеттера оси. Вне прогона и «не объявлено» — без последствий. В прогоне — максимум
        /// этапа; во время входа он только копится (публикует <see cref="EnterPoint"/>), объявление после входа
        /// (нарушение контракта сеттера) публикуется сразу.
        /// </summary>
        /// <param name="seconds">Время точки, игровые секунды.</param>
        private void DeclareTime(float seconds)
        {
            if (_run.ChainIndex < 0 || !ChoreographyTime.IsDeclared(seconds))
                return;
            if (ChoreographyTime.IsDeclared(_stageTime) && seconds <= _stageTime)
                return;

            _stageTime = seconds;
            if (!_entering)
                WriteChannel(_stageTime);
        }

        /// <summary>
        /// Запись канала времени: объявленное время или очистка (<see cref="ChoreographyTime.NotDeclared"/>).
        /// Значение записывается до рассылки, поэтому исключение подписчика канала не отменяет запись: оно уходит в лог,
        /// вход в точку продолжается.
        /// </summary>
        /// <param name="seconds">Время точки, игровые секунды; NaN — очистить.</param>
        private void WriteChannel(float seconds)
        {
            try
            {
                if (ChoreographyTime.IsDeclared(seconds))
                    _channel.SetTime(seconds);
                else
                    _channel.ClearTime();
            }
            catch (Exception e)
            {
                Debug.LogException(e, this);
            }
        }

        /// <summary>
        /// Слушатель оси: её этап завершён (ось зовёт его только в прогоне, после записи <c>StageComplete</c>);
        /// отпуск держателя оси и проверка перехода. Во время входа переход держит страж.
        /// </summary>
        private void OnAxisStageComplete(ChoreographyAxis axis)
        {
            if (_run.ChainIndex < 0)
                return;

            MetricsStageComplete(axis);
            _run.UnlockReadiness(axis);
            if (_run.Readiness.Count == 0)
                TimeController.Accumulate(Next, _stageKey);
        }

        /// <summary>
        /// Волна «этап»: следующая точка цепочки или закрытие «завершена». Пропускается, если поставлен запуск
        /// команды: порядок владельцев в волне не гарантирован, закрытие сделает запуск.
        /// </summary>
        private void Next()
        {
            if (_pendingChain >= 0)
                return;

            MetricsEndPoint();
            var chainIndex = _run.ChainIndex;
            var step = _run.Step + 1;
            if (step < scheme.Chains[chainIndex].Points.Count)
                EnterPoint(chainIndex, step);
            else
                CloseRun(false);
        }

        /// <summary>
        /// Закрытие цепочки: снять переход «этап», закрыть прогон (индексы −1, готовность очищена), вывести оси из
        /// прогона (<c>LeaveRun</c> — их клапаны сняты), сигнал политике, затем событие <c>OnChainEnded</c>.
        /// Оси остаются в текущих состояниях. Оповещения изолированы: исключение политики или подписчика — в лог,
        /// остальные подписчики получают событие, переход (запуск в волне «команда», останов) не обрывается.
        /// </summary>
        private void CloseRun(bool interrupted)
        {
            TimeController.RemoveCall(_stageKey);
            _run.Close();
            foreach (var axis in axes)
                axis.LeaveRun();

            try
            {
                commandPolicy.OnChainEnded(interrupted);
            }
            catch (Exception e)
            {
                Debug.LogException(e, this);
            }

            var handlers = OnChainEnded;
            if (handlers == null)
                return;
            foreach (var handler in handlers.GetInvocationList())
            {
                try
                {
                    ((Action<bool>)handler).Invoke(interrupted);
                }
                catch (Exception e)
                {
                    Debug.LogException(e, this);
                }
            }
        }

        /// <summary>Индекс цепочки по команде (сравнение Ordinal); −1 — нет такой.</summary>
        private int FindChain(string command)
        {
            var chains = scheme.Chains;
            for (var i = 0; i < chains.Count; i++)
                if (string.Equals(chains[i].Command, command, StringComparison.Ordinal))
                    return i;
            return -1;
        }
    }
}
