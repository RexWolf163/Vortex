using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Core.System.Abstractions;
using Vortex.Sdk.Choreography.Abstractions;
using Vortex.Sdk.Choreography.Controllers;
using Vortex.Sdk.Choreography.Model;
using Vortex.Sdk.Choreography.Policies;
using Vortex.Unity.AppSystem.System.TimeSystem;
#if UNITY_EDITOR
using Vortex.Unity.DataTestsSystem.SelfCheck;
#endif

namespace Vortex.Sdk.Choreography.Handlers
{
    /// <summary>
    /// Хореограф — комплексный компонент визуализации объекта: словарь точек и цепочки (<see cref="ChoreographyScheme"/>),
    /// политика команд, оси, канал времени точки, шина событий с белым списком ключей, метрики по флагу отладки.
    /// Ведёт объект по цепочке точек: переход к следующей точке — когда этап завершили все оси.
    /// </summary>
    /// <remarks>
    /// Все переходы — в волнах <see cref="TimeController.Accumulate"/> с приватными ключами «команда» и «этап»;
    /// закрытие цепочки и останов — синхронно. Единственный писатель прогона и канала (через
    /// <see cref="ChoreographyController"/>). Части: данные и жизненный цикл (этот файл), прогон (<c>.Run</c>),
    /// шина (<c>.Bus</c>), метрики (<c>.Metrics</c>), самопроверка (<c>.SelfCheck</c>), редактор (<c>.Editor</c>).
    /// Отдаёт себя через <see cref="IDataStorage"/> по типу <see cref="IChoreographer"/>;
    /// <see cref="IChoreographyStateView"/> — только политике; <see cref="IChoreographyAxisHost"/> — только своим осям.
    /// </remarks>
    [DisallowMultipleComponent]
    public partial class Choreographer : MonoBehaviour, IChoreographer, IChoreographyStateView, IDataStorage
#if UNITY_EDITOR
        , ISelfCheck
#endif
    {
        #region Data

        [SerializeField, Tooltip("Словарь точек-состояний и цепочки команд.")]
        private ChoreographyScheme scheme = new();

        [SerializeReference, Tooltip("Политика команд: выполнить, отложить или отбросить.")]
        private ChoreographyCommandPolicy commandPolicy = new InterruptCommandPolicy();

        [SerializeField, Tooltip("Белый список ключей шины событий.")]
        private string[] eventKeys = new string[0];

        [SerializeField, Tooltip("Оси хореографии — заполняет кнопка Sync.")]
        private ChoreographyAxis[] axes = new ChoreographyAxis[0];

        [SerializeField]
        [InfoBox("Ключ попадает в каждую запись метрик этого хореографа — по нему записи фильтруются в консоли; " +
                 "задавать разным объектам разные ключи.")]
        private string logKey;

        #endregion

        #region Runtime

        /// <summary>Прогон: позиция в цепочке и замок готовности. Один на жизнь хореографа.</summary>
        private readonly ChoreographyRun _run = ChoreographyController.CreateRun();

        /// <summary>Канал времени точки — в инициализаторе: потребитель может включиться до <c>Awake</c>.</summary>
        private readonly ChoreographyTimeChannel _channel = ChoreographyController.CreateTimeChannel();

        /// <summary>Ключ волны «этап» — переход к следующей точке.</summary>
        private readonly object _stageKey = new();

        /// <summary>Ключ волны «команда» — запуск цепочки.</summary>
        private readonly object _commandKey = new();

        /// <summary>Ключ волны сброса осей в начальную точку при включении.</summary>
        private readonly object _resetKey = new();

        /// <summary>Держатель готовности на время входа в точку: переход не ставится до конца входа.</summary>
        private readonly object _entryGuard = new();

        /// <summary>Максимум времени, объявленного в текущем этапе; NaN — не объявлено. Сброс — при открытии этапа.</summary>
        private float _stageTime = ChoreographyTime.NotDeclared;

        /// <summary>Идёт вход в точку: объявления копятся в <see cref="_stageTime"/>, в канал — после входа всех осей.</summary>
        private bool _entering;

        /// <summary>Цепочка, запуск которой поставлен в волну «команда»; −1 — нет.</summary>
        private int _pendingChain = -1;

        /// <summary>Включён: свой флаг из <c>OnEnable</c>/<c>OnDisable</c> (не <c>isActiveAndEnabled</c>).</summary>
        private bool _enabled;

        #endregion

        #region IChoreographer

        /// <inheritdoc />
        public event Action<string> OnEvent;

        /// <inheritdoc />
        public event Action<bool> OnChainEnded;

        /// <inheritdoc />
        public IChoreographyTimeChannel TimeChannel => _channel;

        /// <inheritdoc />
        public IReadOnlyList<string> EventKeys => eventKeys;

        #endregion

        #region IChoreographyStateView

        /// <inheritdoc />
        bool IChoreographyStateView.IsRunning => _run.ChainIndex >= 0 || _pendingChain >= 0;

        /// <inheritdoc />
        int IChoreographyStateView.ChainIndex => _run.ChainIndex;

        /// <inheritdoc />
        int IChoreographyStateView.Step => _run.Step;

        /// <inheritdoc />
        ChoreographyScheme IChoreographyStateView.Scheme => scheme;

        #endregion

        #region IDataStorage

        /// <summary>Ссылки готовы — поднимается один раз в <c>Awake</c>.</summary>
        public event Action OnUpdateLink;

        /// <summary>Отдаёт себя по типу <see cref="IChoreographer"/>; другие типы — <c>null</c>.</summary>
        public T GetData<T>() where T : class => typeof(T) == typeof(IChoreographer) ? this as T : null;

        #endregion

        #region Lifecycle

        private void Awake()
        {
            // Порт, не подписка на публичный StageComplete: исключение чужого подписчика не обрывает сигнал хореографу
            foreach (var axis in axes)
                axis.SetHost(this);

            commandPolicy.Init(RequestLaunch, this);
            OnUpdateLink?.Invoke();
        }

        private void OnEnable()
        {
            _enabled = true;
            TimeController.Accumulate(ResetAxes, _resetKey);
        }

        private void OnDisable()
        {
            _enabled = false;
            TimeController.RemoveCall(_resetKey);
            try
            {
                Stop();
            }
            finally
            {
                MetricsDisable();
            }
        }

        private void OnDestroy()
        {
            foreach (var axis in axes)
                axis.SetHost(null);
        }

        /// <summary>
        /// Волна сброса: оси — в начальную точку (ТЗ 2.1); канал не трогается. Если цепочка уже началась
        /// (её запуск оказался в той же волне раньше), сброс пропускается: первая точка цепочки сама переключает
        /// все оси. Исключение одной оси — в лог, остальные сбрасываются.
        /// </summary>
        private void ResetAxes()
        {
            if (_run.ChainIndex >= 0)
                return;
            foreach (var axis in axes)
            {
                try
                {
                    axis.ResetToDefault();
                }
                catch (Exception e)
                {
                    Debug.LogException(e, axis);
                }
            }
        }

        #endregion
    }
}
