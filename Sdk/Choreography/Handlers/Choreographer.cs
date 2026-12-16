using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Core.System.Abstractions;
using Vortex.Sdk.Choreography.Abstractions;
using Vortex.Sdk.Choreography.Controllers;
using Vortex.Sdk.Choreography.Model;
using Vortex.Sdk.Choreography.Policies;
using Vortex.Sdk.Core.GameCore;
using Vortex.Unity.AppSystem.System.TimeSystem;
#if UNITY_EDITOR
using Vortex.Unity.DataTestsSystem.SelfCheck;
#endif

namespace Vortex.Sdk.Choreography.Handlers
{
    /// <summary>
    /// Хореограф — комплексный компонент визуализации объекта: словарь точек и цепочки (<see cref="ChoreographyScheme"/>),
    /// политика команд, слои точек, канал времени точки, шина событий с белым списком ключей, метрики по флагу отладки.
    /// Ведёт объект по цепочке точек: в точке включён её слой (<see cref="ChoreographyPoint"/>); переход к следующей
    /// точке — когда этап отпустили все держатели слоя (<see cref="ChoreographyStageItem"/>) и истекла минимальная
    /// длительность точки.
    /// </summary>
    /// <remarks>
    /// Все переходы — в волнах <see cref="TimeController.Accumulate"/> с приватными ключами «команда» и «этап»;
    /// закрытие цепочки и останов — синхронно. Единственный писатель прогона и канала (через
    /// <see cref="ChoreographyController"/>) и единственный, кто включает и выключает слои точек. Части: данные и жизненный
    /// цикл (этот файл), прогон (<c>.Run</c>), слои (<c>.Layers</c>), шина (<c>.Bus</c>), метрики (<c>.Metrics</c>),
    /// самопроверка (<c>.SelfCheck</c>), редактор (<c>.Editor</c>).
    /// Отдаёт себя через <see cref="IDataStorage"/> по типу <see cref="IChoreographer"/>;
    /// <see cref="IChoreographyStateView"/> — только политике.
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

        [SerializeField, Tooltip("Слои точек по индексам словаря; пусто — у точки нет слоя. Заполняет кнопка Sync.")]
        private ChoreographyPoint[] layers = new ChoreographyPoint[0];

        [SerializeField, Min(0)]
        [InfoBox("Аварийный клапан: если этап точки не завершился за это время, ошибка в лог (кто держал) и этап " +
                 "завершается сам. Срабатывание — ошибка вёрстки. Игровые секунды, на паузе игры отсчёт заморожен.")]
        private float valveSeconds = 10f;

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

        /// <summary>Ключ волны выключения слоёв при включении хореографа.</summary>
        private readonly object _resetKey = new();

        /// <summary>Держатель готовности на время входа в точку: переход не ставится до конца входа.</summary>
        private readonly object _entryGuard = new();

        /// <summary>Держатель готовности, пока идёт минимальная длительность точки.</summary>
        private readonly object _minHold = new();

        /// <summary>Держатели этапа текущей точки — компоненты слоя, ещё не отпустившие этап.</summary>
        private readonly HashSet<ChoreographyStageItem> _holders = new();

        /// <summary>Максимум времени, объявленного в текущем этапе; NaN — не объявлено. Сброс — при открытии этапа.</summary>
        private float _stageTime = ChoreographyTime.NotDeclared;

        /// <summary>Идёт вход в точку: объявления копятся в <see cref="_stageTime"/>, в канал — после включения слоя.</summary>
        private bool _entering;

        /// <summary>Цепочка, запуск которой поставлен в волну «команда»; −1 — нет.</summary>
        private int _pendingChain = -1;

        /// <summary>Включён: свой флаг из <c>OnEnable</c>/<c>OnDisable</c> (не <c>isActiveAndEnabled</c>).</summary>
        private bool _enabled;

        /// <summary>Слой текущей точки, включённый хореографом; <c>null</c> — слоя нет.</summary>
        private ChoreographyPoint _activeLayer;

        /// <summary>Слой, который хореограф включает прямо сейчас: только его компоненты начинают работу.</summary>
        private ChoreographyPoint _activatingLayer;

        /// <summary>Отсчёт клапана текущего этапа; <c>null</c> — не идёт.</summary>
        private GameTimer _valveTimer;

        /// <summary>Клапан сработал в текущей точке (метрики).</summary>
        private bool _valveFired;

        /// <summary>Отсчёт минимальной длительности точки; <c>null</c> — не идёт.</summary>
        private GameTimer _minTimer;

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
            commandPolicy.Init(RequestLaunch, this);
            OnUpdateLink?.Invoke();
        }

        private void OnEnable()
        {
            _enabled = true;
            // Слои, оставшиеся включёнными с прошлого раза, молчат (их включал не хореограф) — выключаются в волне:
            // переключать объекты внутри включения иерархии нельзя
            TimeController.Accumulate(ResetLayers, _resetKey);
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
                // Слой выключается вместе с иерархией: его компоненты освобождают всё в End
                _activeLayer = null;
                MetricsDisable();
            }
        }

        private void OnDestroy()
        {
            StopValve();
            StopMinHold();
        }

        #endregion
    }
}
