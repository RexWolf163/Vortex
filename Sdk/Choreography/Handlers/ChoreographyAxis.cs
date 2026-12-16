using System;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Core.Extensions.ReactiveValues;
using Vortex.Core.LoggerSystem.Bus;
using Vortex.Core.LoggerSystem.Model;
using Vortex.Sdk.Choreography.Abstractions;
using Vortex.Sdk.Choreography.Controllers;
using Vortex.Sdk.Choreography.Model;
using Vortex.Sdk.Core.GameCore;
using Vortex.Unity.UI.StateSwitcher;
#if UNITY_EDITOR
using Vortex.Unity.DataTestsSystem.SelfCheck;
#endif

namespace Vortex.Sdk.Choreography.Handlers
{
    /// <summary>
    /// Ось хореографии: посредник между хореографом и своим свитчером состояний (состояние на каждую точку словаря).
    /// Хранит завершённость этапа своей оси в текущей точке; объявленное время передаёт хореографу, канал времени
    /// отдаёт своим связям; держит аварийный клапан этапа.
    /// </summary>
    /// <remarks>
    /// Обратной ссылки на компонент хореографа нет: хореограф ставит оси свой порт (<see cref="IChoreographyAxisHost"/>) —
    /// сигнал завершения этапа, приём объявленного времени, канал времени. Ось живёт в дереве своего хореографа.
    /// Запись <see cref="StageComplete"/> изолирована: исключение его подписчика — в лог, порт сигнал получает всё
    /// равно (он вызывается после рассылки, не из неё).
    /// Клапан взводится при входе в точку до хука и переключения свитчера: исключение хука, свитчера или элемента
    /// состояния не отменяет отсчёт. Штатное завершение этапа и выход из прогона снимают отсчёт; срабатывание —
    /// ошибка в лог и завершение этапа. Отсчёт — <see cref="GameTimer"/>: на паузе игры заморожен.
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

        [SerializeField, Min(0)]
        [InfoBox("Аварийный клапан: если этап оси не завершился штатно за это время, ошибка в лог и этап " +
                 "завершается сам. Срабатывание — ошибка вёрстки. Игровые секунды, на паузе игры отсчёт заморожен.")]
        private float valveSeconds = 10f;

        /// <summary>Отсчёт клапана текущего этапа; <c>null</c> — не идёт.</summary>
        private GameTimer _valveTimer;

        /// <summary>Клапан этой оси сработал в текущей точке (метрики).</summary>
        private bool _valveFired;

        /// <summary>Индекс точки текущего этапа — для сообщения клапана; -1 — вне этапа.</summary>
        private int _point = -1;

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

        /// <summary>Имя текущего состояния свитчера; вне состояния — «—».</summary>
        internal string CurrentPointName => PointName(switcher.State);

        /// <summary>
        /// Этап оси завершён — вызывают элементы состояния (через <c>UnityEvent</c>) и клапан.
        /// Повторный вызов в той же точке и вызов вне прогона (запоздалое прибытие после останова, начальная точка)
        /// ничего не делают. Порядок: снятие клапана, признак <see cref="StageComplete"/> (исключение подписчика —
        /// в лог), порт хореографа, хук <see cref="OnStageComplete"/>.
        /// </summary>
        public void CompleteStage()
        {
            if (!_inRun || StageComplete.Value)
                return;
            StopValve();
            WriteStage(true);
            _host?.OnAxisStageComplete(this);
            OnStageComplete();
        }

        /// <summary>Порт хореографа. Ставит хореограф в <c>Awake</c>; <c>null</c> — снять.</summary>
        /// <param name="host">Порт.</param>
        internal void SetHost(IChoreographyAxisHost host) => _host = host;

        /// <summary>
        /// Вход в точку: этап не завершён, клапан взведён, свитчер переключается в точку; если он уже в ней —
        /// перезапуск состояния (<c>Set(-1)</c>, затем <c>Set(point)</c>): элементы проходят <c>DefaultState</c> и
        /// <c>Set</c> заново и сами решают, достигнута ли цель (устаревшему состоянию свитчера ось не доверяет).
        /// </summary>
        /// <param name="point">Индекс точки словаря.</param>
        internal void Enter(int point)
        {
            _inRun = true;
            _point = point;
            WriteStage(false);
            _valveFired = false;
            ArmValve();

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

        /// <summary>Цепочка закрыта: ось вне прогона, клапан снят (состояние свитчера не меняется).</summary>
        internal void LeaveRun()
        {
            _inRun = false;
            _point = -1;
            StopValve();
        }

        /// <summary>
        /// Возврат в начальную точку при включении хореографа: свитчер — в <see cref="ChoreographyScheme.DefaultPointIndex"/>.
        /// Вне прогона: объявленное сеттером начального состояния время хореограф игнорирует.
        /// </summary>
        internal void ResetToDefault() => switcher.Set(ChoreographyScheme.DefaultPointIndex);

        private void OnDestroy() => StopValve();

        /// <summary>Отсчёт клапана заново — на каждый вход в точку.</summary>
        private void ArmValve()
        {
            StopValve();
            _valveTimer = new GameTimer(valveSeconds, FireValve);
        }

        private void StopValve()
        {
            _valveTimer?.Dispose();
            _valveTimer = null;
        }

        /// <summary>
        /// Срабатывание клапана: ось вне прогона или этап уже завершён — молча (страховка: оба случая снимают отсчёт);
        /// иначе ошибка в лог и завершение этапа.
        /// </summary>
        private void FireValve()
        {
            _valveTimer = null;
            if (!_inRun || StageComplete.Value)
                return;

            Log.Print(LogLevel.Error,
                $"[Choreography] клапан: ось «{name}», точка «{PointName(_point)}» — этап не завершился " +
                $"за {valveSeconds} с игрового времени, завершён клапаном.", this);
            _valveFired = true;
            CompleteStage();
        }

        /// <summary>Имя состояния свитчера по индексу; вне диапазона — «—».</summary>
        private string PointName(int index) =>
            index >= 0 && index < switcher.States.Length ? switcher.States[index].Name : "—";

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
        /// Исключение хука обрывает вход оси до переключения (ошибка в лог); клапан к этому моменту взведён — этап
        /// завершит он.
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
