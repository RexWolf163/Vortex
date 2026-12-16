using System;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Core.Extensions.ReactiveValues;
using Vortex.Core.LoggerSystem.Bus;
using Vortex.Core.LoggerSystem.Model;
using Vortex.Sdk.Choreography.Abstractions;
using Vortex.Sdk.Choreography.Controllers;
using Vortex.Sdk.Choreography.Model;
using Vortex.Unity.UI.StateSwitcher;
#if UNITY_EDITOR
using Vortex.Unity.DataTestsSystem.SelfCheck;
#endif

namespace Vortex.Sdk.Choreography.Handlers
{
    /// <summary>
    /// Ось хореографии: посредник между хореографом и своим свитчером состояний (состояние на каждую точку словаря).
    /// Хранит завершённость этапа своей оси в текущей точке; объявленное время передаёт хореографу, канал времени
    /// отдаёт своим связям.
    /// </summary>
    /// <remarks>
    /// Обратной ссылки на компонент хореографа нет: хореограф ставит оси свой порт (<see cref="IChoreographyAxisHost"/>) —
    /// сигнал завершения этапа, приём объявленного времени, канал времени. Ось живёт в дереве своего хореографа.
    /// Запись <see cref="StageComplete"/> изолирована: исключение его подписчика — в лог, порт сигнал получает всё
    /// равно (он вызывается после рассылки, не из неё).
    /// Наследник расширяет поведение через <see cref="OnEnterPoint"/> и <see cref="OnStageComplete"/>.
    /// </remarks>
    [DisallowMultipleComponent]
    public partial class ChoreographyAxis : MonoBehaviour
#if UNITY_EDITOR
        , ISelfCheck
#endif
    {
        [SerializeField, Required, Tooltip("Свитчер оси: состояния совпадают со словарём точек по порядку и именам.")]
        private UIStateSwitcher switcher;

        /// <summary>Клапан этой оси сработал в текущей точке (метрики).</summary>
        private bool _valveFired;

        /// <summary>Ось в прогоне: от входа в точку до закрытия цепочки хореографом.</summary>
        private bool _inRun;

        /// <summary>Порт хореографа; <c>null</c> — хореограф не подключён.</summary>
        private IChoreographyAxisHost _host;

        /// <summary>
        /// Этап оси в текущей точке завершён. Заперт ключом хореографии: пишет только ось
        /// (вход в точку — <c>false</c>, <see cref="CompleteStage"/> — <c>true</c>); читать и слушать — всем.
        /// </summary>
        public BoolData StageComplete { get; } = ChoreographyController.CreateStageComplete();

        /// <summary>Свитчер оси.</summary>
        internal UIStateSwitcher Switcher => switcher;

        /// <summary>Канал времени точки на чтение — для связей оси; <c>null</c> — хореограф не подключён.</summary>
        internal IChoreographyTimeChannel TimeChannel => _host?.TimeChannel;

        /// <summary>Клапан этой оси сработал в текущей точке.</summary>
        internal bool ValveFired => _valveFired;

        /// <summary>
        /// Ось в прогоне: от входа в точку до закрытия цепочки. Вне прогона клапан молчит — оси остаются в состояниях
        /// после останова и конца цепочки, их отсчёт ошибкой вёрстки не считается.
        /// </summary>
        internal bool InRun => _inRun;

        /// <summary>Имя текущего состояния свитчера; вне состояния — «—».</summary>
        internal string CurrentPointName
        {
            get
            {
                var state = switcher.State;
                return state >= 0 && state < switcher.States.Length ? switcher.States[state].Name : "—";
            }
        }

        /// <summary>
        /// Этап оси завершён — вызывают элементы состояния (через <c>UnityEvent</c>) и клапан.
        /// Повторный вызов в той же точке и вызов вне прогона (запоздалое прибытие после останова, начальная точка)
        /// ничего не делают. Порядок: признак <see cref="StageComplete"/> (исключение подписчика — в лог), порт
        /// хореографа, хук <see cref="OnStageComplete"/>.
        /// </summary>
        public void CompleteStage()
        {
            if (!_inRun || StageComplete.Value)
                return;
            WriteStage(true);
            _host?.OnAxisStageComplete(this);
            OnStageComplete();
        }

        /// <summary>Порт хореографа. Ставит хореограф в <c>Awake</c>; <c>null</c> — снять.</summary>
        /// <param name="host">Порт.</param>
        internal void SetHost(IChoreographyAxisHost host) => _host = host;

        /// <summary>
        /// Вход в точку: этап не завершён, свитчер переключается в точку; если он уже в ней — перезапуск состояния
        /// (<c>Set(-1)</c>, затем <c>Set(point)</c>): элементы проходят <c>DefaultState</c> и <c>Set</c> заново и сами
        /// решают, достигнута ли цель (устаревшему состоянию свитчера ось не доверяет).
        /// </summary>
        /// <param name="point">Индекс точки словаря.</param>
        internal void Enter(int point)
        {
            _inRun = true;
            WriteStage(false);
            _valveFired = false;

            if (!switcher.gameObject.activeInHierarchy)
                Log.Print(LogLevel.Error,
                    $"[Choreography] ось «{name}»: свитчер неактивен при входе в точку {point} — переключение может быть " +
                    "только запомнено (Awake свитчера не было), элементы состояния не работают; этап может не завершиться.",
                    this);

            OnEnterPoint(point);
            if (switcher.State == point)
                switcher.Set(-1);
            switcher.Set(point);
        }

        /// <summary>
        /// Сеттер текущего состояния объявил время точки — передать хореографу. Хореограф держит максимум объявлений
        /// этапа, вне прогона объявление игнорирует.
        /// </summary>
        /// <param name="seconds">Время точки, игровые секунды.</param>
        internal void DeclareTime(float seconds) => _host?.DeclareTime(seconds);

        /// <summary>Клапан этой оси сработал (метрики).</summary>
        internal void OnValveFired() => _valveFired = true;

        /// <summary>Цепочка закрыта: ось вне прогона (состояние свитчера не меняется).</summary>
        internal void LeaveRun() => _inRun = false;

        /// <summary>
        /// Возврат в начальную точку при включении хореографа: свитчер — в <see cref="ChoreographyScheme.DefaultPointIndex"/>.
        /// Вне прогона: объявленное сеттером начального состояния время хореограф игнорирует.
        /// </summary>
        internal void ResetToDefault() => switcher.Set(ChoreographyScheme.DefaultPointIndex);

        /// <summary>
        /// Записать признак этапа. Значение записывается до рассылки, поэтому исключение подписчика не отменяет запись:
        /// оно уходит в лог, вход и завершение этапа продолжаются.
        /// </summary>
        /// <param name="complete">Этап завершён.</param>
        private void WriteStage(bool complete)
        {
            try
            {
                if (complete)
                    ChoreographyController.CompleteStage(StageComplete);
                else
                    ChoreographyController.ResetStage(StageComplete);
            }
            catch (Exception e)
            {
                Debug.LogException(e, this);
            }
        }

        /// <summary>
        /// Ось входит в точку: всегда раньше <see cref="OnStageComplete"/> этой точки — до переключения свитчера
        /// (свитчер ещё в прежнем состоянии: не читать <c>CurrentPointName</c>/<c>State</c> как новую точку).
        /// Исключение хука обрывает вход оси до переключения (ошибка в лог): клапан не взведён, ось держит готовность
        /// до останова.
        /// </summary>
        /// <param name="point">Индекс точки словаря.</param>
        protected virtual void OnEnterPoint(int point)
        {
        }

        /// <summary>Этап оси в текущей точке завершён (только в прогоне — после <see cref="OnEnterPoint"/> этой точки).</summary>
        protected virtual void OnStageComplete()
        {
        }
    }
}
