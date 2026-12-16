using System;
using System.Text;
using UnityEngine;
using Vortex.Core.LoggerSystem.Bus;
using Vortex.Core.LoggerSystem.Model;
using Vortex.Sdk.Choreography.Controllers;
using Vortex.Sdk.Choreography.Model;
using Vortex.Sdk.Core.GameCore;
using Vortex.Unity.AppSystem.System.TimeSystem;

namespace Vortex.Sdk.Choreography.Handlers
{
    /// <summary>
    /// Слои точек: включение слоя точки и выключение прочих, учёт держателей этапа, минимальная длительность точки,
    /// аварийный клапан этапа.
    /// </summary>
    /// <remarks>
    /// Включённым бывает только слой текущей точки: при входе в точку выключаются все прочие слои (в том числе
    /// оставшиеся включёнными с прошлого включения хореографа), слой точки выключается и включается заново — его
    /// компоненты проходят <c>End</c>/<c>Begin</c>. Компоненты начинают работу только при включении слоя хореографом.
    /// Держатели берут готовность из <c>Begin</c>, то есть во время входа в точку; позже — не берут.
    /// Клапан и минимальная длительность — <see cref="GameTimer"/>: на паузе игры заморожены.
    /// </remarks>
    public partial class Choreographer
    {
        /// <summary>
        /// Компонент на слое, который хореограф включает прямо сейчас, — ему можно начинать работу. Иные включения
        /// (объект включили с уже включённым слоем, слой включили вручную) компоненты пропускают.
        /// </summary>
        /// <param name="item">Компонент слоя.</param>
        internal bool IsActivating(ChoreographyStageItem item) =>
            _activatingLayer != null && item.transform.IsChildOf(_activatingLayer.transform);

        /// <summary>
        /// Компонент слоя держит этап точки. Только во время входа в точку и в прогоне; иначе — <c>false</c>
        /// (компонент работает, но точку не держит).
        /// </summary>
        /// <param name="item">Держатель.</param>
        internal bool HoldStage(ChoreographyStageItem item)
        {
            if (!_entering || _run.ChainIndex < 0)
                return false;
            _holders.Add(item);
            _run.LockReadiness(item);
            return true;
        }

        /// <summary>
        /// Держатель закончил: отпуск готовности и проверка перехода. Вне прогона и не держатель текущей точки —
        /// ничего. Во время входа переход держит страж.
        /// </summary>
        /// <param name="item">Держатель.</param>
        internal void ReleaseStage(ChoreographyStageItem item)
        {
            if (_run.ChainIndex < 0 || !_holders.Remove(item))
                return;
            MetricsStageComplete(item);
            _run.UnlockReadiness(item);
            ScheduleNextIfReady();
        }

        /// <summary>Готовность свободна и прогон идёт — переход в волне «этап».</summary>
        private void ScheduleNextIfReady()
        {
            if (_run.ChainIndex >= 0 && _run.Readiness.Count == 0)
                TimeController.Accumulate(Next, _stageKey);
        }

        /// <summary>Слой точки по индексу словаря; нет — <c>null</c>.</summary>
        private ChoreographyPoint LayerAt(int point) =>
            point >= 0 && point < layers.Length ? layers[point] : null;

        /// <summary>
        /// Слой точки — включён заново, прочие выключены. Включение отмечается как сделанное хореографом: компоненты
        /// слоя начинают работу. Исключения компонентов Unity пишет в лог сама, вход продолжается.
        /// </summary>
        /// <param name="point">Индекс точки словаря.</param>
        private void SwitchLayer(int point)
        {
            var next = LayerAt(point);
            foreach (var layer in layers)
                if (layer != null && layer.gameObject.activeSelf)
                    layer.gameObject.SetActive(false);

            _activeLayer = next;
            if (next == null)
                return;

            _activatingLayer = next;
            try
            {
                next.gameObject.SetActive(true);
            }
            finally
            {
                _activatingLayer = null;
            }
        }

        /// <summary>
        /// Волна выключения слоёв после включения хореографа. Если цепочка уже началась (её запуск оказался в той же
        /// волне раньше), пропускается: вход в точку сам выключил прочие слои.
        /// </summary>
        private void ResetLayers()
        {
            if (_run.ChainIndex >= 0)
                return;
            _activeLayer = null;
            foreach (var layer in layers)
            {
                if (layer == null || !layer.gameObject.activeSelf)
                    continue;
                try
                {
                    layer.gameObject.SetActive(false);
                }
                catch (Exception e)
                {
                    Debug.LogException(e, layer);
                }
            }
        }

        /// <summary>Минимальная длительность слоя точки: держит готовность, пока не истечёт.</summary>
        private void StartMinHold(ChoreographyPoint layer)
        {
            StopMinHold();
            if (layer == null || layer.MinSeconds <= 0f)
                return;
            _run.LockReadiness(_minHold);
            _minTimer = new GameTimer(layer.MinSeconds, OnMinHoldElapsed);
        }

        private void OnMinHoldElapsed()
        {
            _minTimer = null;
            if (_run.ChainIndex < 0)
                return;
            _run.UnlockReadiness(_minHold);
            ScheduleNextIfReady();
        }

        private void StopMinHold()
        {
            _minTimer?.Dispose();
            _minTimer = null;
        }

        /// <summary>Отсчёт клапана заново — на каждый вход в точку.</summary>
        private void ArmValve()
        {
            StopValve();
            _valveFired = false;
            _valveTimer = new GameTimer(valveSeconds, FireValve);
        }

        private void StopValve()
        {
            _valveTimer?.Dispose();
            _valveTimer = null;
        }

        /// <summary>
        /// Срабатывание клапана: вне прогона — молча; иначе ошибка в лог (кто держал этап) и этап завершается:
        /// держатели отпущены, минимальная длительность снята.
        /// </summary>
        private void FireValve()
        {
            _valveTimer = null;
            if (_run.ChainIndex < 0)
                return;

            var held = new StringBuilder();
            foreach (var holder in _holders)
                held.Append(held.Length == 0 ? string.Empty : ", ")
                    .Append(holder != null ? $"{holder.name} ({holder.GetType().Name})" : "уничтожен");
            Log.Print(LogLevel.Error,
                $"[Choreography] клапан «{name}»: точка «{CurrentPointName()}» не завершилась за {valveSeconds} с " +
                $"игрового времени, завершена клапаном. Держали: {(held.Length > 0 ? held.ToString() : "—")}" +
                $"{(_minTimer != null ? ", минимальная длительность" : string.Empty)}.", this);

            _valveFired = true;
            _holders.Clear();
            StopMinHold();
            _run.ClearReadiness();
            ScheduleNextIfReady();
        }

        /// <summary>Имя точки текущего шага; вне прогона — «—».</summary>
        private string CurrentPointName() => _run.ChainIndex >= 0
            ? scheme.Points[scheme.Chains[_run.ChainIndex].Points[_run.Step]]
            : "—";

        /// <summary>Этап точки закрыт (переход или закрытие цепочки): держатели, минимум и клапан сняты.</summary>
        private void ReleaseStageState()
        {
            _holders.Clear();
            StopMinHold();
            StopValve();
        }
    }
}
