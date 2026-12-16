using System.Text;
using Vortex.Core.LoggerSystem.Bus;
using Vortex.Core.LoggerSystem.Model;
using Vortex.Core.SettingsSystem.Bus;
using Vortex.Sdk.Choreography.Model;
using Vortex.Sdk.Core.GameCore;
using Vortex.Unity.AppSystem.System.TimeSystem;

namespace Vortex.Sdk.Choreography.Handlers
{
    /// <summary>
    /// Метрики синхронизации (ТЗ 2.12): только при флаге <c>ChoreographyDebugMode</c> настроек отладки.
    /// По каждой завершённой точке — одна запись в лог с ключом <see cref="logKey"/>: цепочка, точка, время канала,
    /// фактическое время точки, ось-лидер, рассинхрон, сработавшие клапаны. Ничего не хранится между точками.
    /// </summary>
    /// <remarks>
    /// Время — игровые секунды: <see cref="Stopwatch"/> на паузе игры (<see cref="GameController"/>) заморожен.
    /// Фактическое время точки — от входа до последнего завершения этапа; рассинхрон — между первым и последним
    /// завершением этапа среди осей; лидер — ось, завершившая этап последней. Прерванная точка записи не даёт.
    /// </remarks>
    public partial class Choreographer
    {
        /// <summary>Секундомер точки; создаётся при первом замере.</summary>
        private Stopwatch _metricsWatch;

        /// <summary>Подписан на смену состояния игры (пауза секундомера).</summary>
        private bool _metricsPauseSubscribed;

        /// <summary>Замер текущей точки идёт.</summary>
        private bool _metricsOn;

        /// <summary>Время первого завершения этапа в точке; NaN — ещё не было.</summary>
        private float _metricsFirst;

        /// <summary>Время последнего завершения этапа в точке; NaN — ещё не было.</summary>
        private float _metricsLast;

        /// <summary>Ось, завершившая этап последней.</summary>
        private ChoreographyAxis _metricsLeader;

        /// <summary>Вход в точку: при флаге — секундомер с нуля, текущая пауза игры применяется сразу.</summary>
        private void MetricsBeginPoint()
        {
            _metricsOn = Settings.Data()?.ChoreographyDebugMode ?? false;
            if (!_metricsOn)
                return;

            _metricsWatch ??= new Stopwatch();
            _metricsWatch.Reset();
            _metricsWatch.Start();
            if (!_metricsPauseSubscribed)
            {
                GameController.OnGameStateChanged += OnMetricsGameStateChanged;
                _metricsPauseSubscribed = true;
            }

            OnMetricsGameStateChanged();
            _metricsFirst = ChoreographyTime.NotDeclared;
            _metricsLast = ChoreographyTime.NotDeclared;
            _metricsLeader = null;
        }

        /// <summary>Этап оси завершён: метки первого и последнего завершения, лидер.</summary>
        private void MetricsStageComplete(ChoreographyAxis axis)
        {
            if (!_metricsOn)
                return;

            var now = (float)_metricsWatch.Elapsed.TotalSeconds;
            if (!ChoreographyTime.IsDeclared(_metricsFirst))
                _metricsFirst = now;
            _metricsLast = now;
            _metricsLeader = axis;
        }

        /// <summary>Выход из завершённой точки: одна запись в лог.</summary>
        private void MetricsEndPoint()
        {
            if (!_metricsOn)
                return;
            _metricsOn = false;
            _metricsWatch.Stop();

            var chain = scheme.Chains[_run.ChainIndex];
            var point = scheme.Points[chain.Points[_run.Step]];
            var completed = ChoreographyTime.IsDeclared(_metricsLast);

            var valves = new StringBuilder();
            foreach (var axis in axes)
                if (axis.ValveFired)
                    valves.Append(valves.Length == 0 ? string.Empty : ", ").Append(axis.name);

            Log.Print(LogLevel.Common,
                $"[{logKey}] цепочка «{chain.Command}», точка «{point}» (шаг {_run.Step}): " +
                $"канал {_channel.Time.Value} с, факт {(completed ? $"{_metricsLast} с" : "—")}, " +
                $"лидер «{(_metricsLeader != null ? _metricsLeader.name : "—")}», " +
                $"рассинхрон {(completed ? $"{_metricsLast - _metricsFirst} с" : "—")}, " +
                $"клапан: {(valves.Length > 0 ? valves.ToString() : "нет")}.", this);
        }

        /// <summary>Выключение: замер снят, отписка от состояния игры.</summary>
        private void MetricsDisable()
        {
            _metricsOn = false;
            _metricsWatch?.Stop();
            if (!_metricsPauseSubscribed)
                return;
            GameController.OnGameStateChanged -= OnMetricsGameStateChanged;
            _metricsPauseSubscribed = false;
        }

        /// <summary>Пауза игры — секундомер заморожен; игра идёт — отсчёт продолжается.</summary>
        private void OnMetricsGameStateChanged()
        {
            if (!_metricsOn)
                return;
            if (GameController.GetState() == GameStates.Paused)
                _metricsWatch.SetPause();
            else
                _metricsWatch.Resume();
        }
    }
}
