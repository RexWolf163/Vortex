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
    /// отпуск этапа держателями слоя, переход в волне «этап», закрытие цепочки, останов.
    /// </summary>
    /// <remarks>
    /// Вход в точку держит готовность стражем <c>_entryGuard</c>: держатели, отпустившие этап во время входа,
    /// отпускают его сразу, переход ставится только после входа (проверка <c>Count == 0</c> после отпуска стража).
    /// После включения слоя проверяется, идёт ли прогон: останов изнутри обрывает вход.
    /// Время точки: компоненты слоя объявляют его синхронно при включении; хореограф принимает объявления в прогоне,
    /// держит максимум этапа и публикует его в канал после включения слоя целиком — читающие подписаны на канал.
    /// Вне прогона объявления игнорируются.
    /// Закрытие: сперва прогон (индексы −1, готовность очищена) и состояние этапа, затем сигнал политике, затем
    /// событие <c>OnChainEnded</c> — команда подписчика из события не затирается отложенной командой политики.
    /// Слой последней точки остаётся включённым: его компоненты продолжают работу (например, цикл анимации покоя).
    /// </remarks>
    public partial class Choreographer
    {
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

            // Неуправляемая цепочка поставлена или идёт — команда отбрасывается до политики: штатный исход, не ошибка
            if (IsUncontrolled)
            {
                Log.Print(LogLevel.Common, $"[Choreography] «{name}»: идёт неуправляемая цепочка — команда " +
                                           $"«{command}» отброшена.", this);
                return;
            }

            commandPolicy.OnCommand(chainIndex);
        }

        /// <inheritdoc />
        public bool IsUncontrolled =>
            (_pendingChain >= 0 && scheme.Chains[_pendingChain].Uncontrolled) ||
            (_run.ChainIndex >= 0 && scheme.Chains[_run.ChainIndex].Uncontrolled);

        /// <inheritdoc />
        public bool IsUncontrolledCommand(string command)
        {
            var chainIndex = FindChain(command);
            return chainIndex >= 0 && scheme.Chains[chainIndex].Uncontrolled;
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
        /// Вход в точку шага: позиция, открытие этапа (максимум времени сброшен, канал очищен, клапан взведён), слой
        /// точки включается заново, прочие выключены (держатели берут готовность, компоненты объявляют время),
        /// минимальная длительность, публикация максимума в канал, отпуск стража.
        /// </summary>
        /// <remarks>
        /// После очистки канала и после включения слоя проверяется, идёт ли прогон: останов изнутри обрывает вход.
        /// Страж отпускается всегда (<c>finally</c>); переход ставится, только если прогон идёт.
        /// Максимум публикуется после включения слоя целиком: порядок компонентов внутри слоя не важен.
        /// Исключения подписчиков канала времени — в лог, вход продолжается. Исключения компонентов при включении
        /// слоя Unity пишет в лог сама; сбойный держатель, успевший взять готовность, держит этап до клапана — клапан
        /// взводится до включения слоя.
        /// </remarks>
        private void EnterPoint(int chainIndex, int step)
        {
            var point = scheme.Chains[chainIndex].Points[step];
            _run.SetPosition(chainIndex, step);
            ReleaseStageState();
            _stageTime = ChoreographyTime.NotDeclared;
            WriteChannel(ChoreographyTime.NotDeclared);
            if (_run.ChainIndex < 0)
                return;
            MetricsBeginPoint();

            _run.LockReadiness(_entryGuard);
            _entering = true;
            try
            {
                ArmValve();
                SwitchLayer(point);
                if (_run.ChainIndex < 0)
                    return;
                StartMinHold(_activeLayer);

                _entering = false;
                if (ChoreographyTime.IsDeclared(_stageTime))
                    WriteChannel(_stageTime);
            }
            finally
            {
                _entering = false;
                _run.UnlockReadiness(_entryGuard);
                ScheduleNextIfReady();
            }
        }

        /// <summary>
        /// Объявление времени от компонента слоя. Вне прогона и «не объявлено» — без последствий. В прогоне — максимум
        /// этапа; во время входа он только копится (публикует <see cref="EnterPoint"/>), объявление после входа
        /// публикуется сразу.
        /// </summary>
        /// <param name="seconds">Время точки, игровые секунды.</param>
        internal void DeclareTime(float seconds)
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
        /// Закрытие цепочки: снять переход «этап», закрыть прогон (индексы −1, готовность очищена), снять состояние
        /// этапа (держатели, минимальная длительность, клапан), сигнал политике, затем событие <c>OnChainEnded</c>.
        /// Слой текущей точки остаётся включённым. Оповещения изолированы: исключение политики или подписчика — в лог,
        /// остальные подписчики получают событие, переход (запуск в волне «команда», останов) не обрывается.
        /// </summary>
        private void CloseRun(bool interrupted)
        {
            TimeController.RemoveCall(_stageKey);
            _run.Close();
            ReleaseStageState();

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
