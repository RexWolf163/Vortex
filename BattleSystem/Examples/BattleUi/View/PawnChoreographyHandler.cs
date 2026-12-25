using System;
using Vortex.BattleSystem.Examples.BattleUi.View.Show;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Traits.Model;
using Vortex.Sdk.Choreography.Abstractions;
using Vortex.Sdk.Choreography.Handlers;
using Vortex.Unity.AppSystem.System.TimeSystem;
using Vortex.Unity.DatabaseSystem.Attributes;
using Vortex.Unity.UI.Misc;

namespace Vortex.BattleSystem.Examples.BattleUi.View
{
    /// <summary>
    /// Связка пешки боя с хореографом (<see cref="Choreographer"/>): кто и когда запускает его цепочки и что делается
    /// по их концу.
    /// <list type="bullet">
    /// <item><see cref="RunCommand"/> — команда хореографу, например из элементов состояний свитчера View пешки
    /// (<c>EventFire</c>). Запуск — в конце кадра (<see cref="TimeController"/>): View включается раньше хореографа,
    /// команда из его начального состояния иначе ушла бы на выключенный хореограф. Несколько команд в одном кадре —
    /// исполняется последняя.</item>
    /// <item>Атака пешки из хранилища началась (<see cref="BattleShowBus.OnAttackStarted"/>) — команда способности по
    /// привязкам (<see cref="binds"/>), нет привязки — <see cref="attackCommand"/>. Такая цепочка — удар: по её концу
    /// (любому, в том числе прерыванию) показ применения закрывается (<see cref="BattleShowBus.Finish"/>). Удар, который
    /// не запустится, закрывает свой показ сразу: иначе ход ждал бы его вечно.</item>
    /// <item>Цепочка удара запускается не в конце кадра, а через <see cref="strikeDelay"/> (по умолчанию 0.6 с): цели,
    /// выведенные к удару, успевают проиграть появление. Отсчёт — по времени <see cref="TimeController"/>, паузу игры
    /// он не учитывает.</item>
    /// <item>Перед каждой командой идущая цепочка останавливается (<c>Stop</c>): её конец приходит прерыванием сразу,
    /// и следующий конец — уже конец новой цепочки.</item>
    /// <item>Неуправляемая цепочка идёт — новые команды отбрасываются: ни запроса, ни останова. Она ещё ждёт запуска —
    /// отбрасываются подготовка и команды состояний View, новый удар её сменяет.</item>
    /// <item>Подготовка: способность, которую готовит пешка, делающая ход (<see cref="BattleShowBus.PreparedAbility"/>), —
    /// команда подготовки по привязкам (<see cref="Bind.Prepare"/>, без привязки —
    /// <see cref="attackPrepareCommand"/>): обычная цепочка, обычно из одной точки (StepForward), где пешка и остаётся.
    /// Подготовка снята (или у способности нет команды подготовки) — <see cref="restCommand"/> (у пешки игрока — покой
    /// своего хода, Active).
    /// Состояние View или удар ещё не доиграны — подготовка их не прерывает: она сверяется по их концу. Сами они
    /// подготовку сменяют, и после них она запускается снова, если ещё нужна.</item>
    /// <item>Концы цепочек — два разных сигнала. Доиграно состояние View или удар — <see cref="onChainCompleted"/>,
    /// например <c>PlayerPawnView.CompleteAnimation</c>. Доиграна подготовка или возврат из неё —
    /// <see cref="onPrepareCompleted"/>: View подготовку не запускала и её конца не ждёт. Прерванная цепочка и цепочка,
    /// за которой уже ждёт запуска другая команда, сигнала не дают.</item>
    /// <item>Выключение посреди удара или до его запуска — показ применения закрывается.</item>
    /// </list>
    /// </summary>
    public class PawnChoreographyHandler : DataStorageView<PawnShowData>
    {
        /// <summary>
        /// Привязка способности к команде хореографа
        /// </summary>
        [Serializable]
        public class Bind
        {
            [SerializeField, DbRecord(typeof(AbilityDefinition)), HideLabel, HorizontalGroup("Main")]
            private string ability;

            [SerializeField, HideLabel, HorizontalGroup("Main"), ValueDropdown("GetCommandItems")]
            private string command;

            [SerializeField, LabelText("Подготовка"), LabelWidth(75), ValueDropdown("GetOptionalCommandItems")]
            [Tooltip("Команда подготовки (режим выбора целей); пусто — без подготовки.")]
            private string prepare;

#if UNITY_EDITOR
            /// <summary>Хэндлер-владелец — источник выпадашек команд; выставляет хэндлер перед отрисовкой привязок</summary>
            internal PawnChoreographyHandler EditorOwner { get; set; }

            private ValueDropdownList<string> GetCommandItems() =>
                EditorOwner != null ? EditorOwner.GetCommandItems() : new ValueDropdownList<string>();

            private ValueDropdownList<string> GetOptionalCommandItems() =>
                EditorOwner != null ? EditorOwner.GetOptionalCommandItems() : new ValueDropdownList<string>();

            /// <summary>
            /// Заголовок свёрнутой привязки: способность → команда (подготовка). Имя способности — по её пресету через
            /// драйвер базы; пресета нет — GUID
            /// </summary>
            internal string EditorLabel
            {
                get
                {
                    var name = "—";
                    if (!string.IsNullOrEmpty(ability))
                    {
                        var driver = Vortex.Core.DatabaseSystem.Bus.Database.GetDriver()
                            as Vortex.Core.DatabaseSystem.IDriverEditor;
                        var preset = driver?.GetPresetForRecord(ability)
                            as Vortex.Unity.DatabaseSystem.Presets.IRecordPreset;
                        name = preset != null ? preset.Name : ability;
                    }

                    var label = $"{name} → {(string.IsNullOrEmpty(command) ? "—" : command)}";
                    return string.IsNullOrEmpty(prepare) ? label : $"{label}  ({prepare})";
                }
            }
#endif

            public string Ability => ability;

            public string Command => command;

            /// <summary>Команда подготовки; пусто — без подготовки</summary>
            public string Prepare => prepare;
        }

        [SerializeField, Required] private Choreographer choreographer;

        [SerializeField, ValueDropdown("GetCommandItems"), Tooltip("Команда удара для способности без привязки.")]
        private string attackCommand = "BaseAttack";

        [SerializeField, ValueDropdown("GetOptionalCommandItems")]
        [Tooltip("Команда подготовки для способности без привязки; пусто — без подготовки.")]
        private string attackPrepareCommand;

        [SerializeField, ValueDropdown("GetCommandItems"), Tooltip("Команда возврата, когда подготовка снята.")]
        private string restCommand = "Idle";

        [SerializeField, Min(0)]
        [Tooltip("Пауза перед запуском цепочки удара, секунды: цели уже выведены и успевают проиграть появление.")]
        private float strikeDelay = 0.6f;

        [SerializeField, Tooltip("Способность → команды удара и подготовки.")]
        [ListDrawerSettings(ListElementLabelName = "EditorLabel"), OnInspectorGUI("BindOwners", false)]
        private Bind[] binds = new Bind[0];

        [SerializeField, Tooltip("Состояние пешки или удар доиграны до конца. О подготовке — отдельное событие ниже.")]
        private UnityEvent onChainCompleted = new();

        [SerializeField, Tooltip("Подготовка способности или возврат из неё доиграны до конца.")]
        private UnityEvent onPrepareCompleted = new();

        /// <summary>
        /// Показ, чей удар играет идущая цепочка: по её концу он закрывается; идёт не удар — <c>null</c>
        /// </summary>
        private AbilityShow _strike;

        /// <summary>
        /// Команда, ждущая запуска; нет — <c>null</c>
        /// </summary>
        private string _pending;

        /// <summary>
        /// Показ, чей удар ждёт запуска; ждёт не удар — <c>null</c>
        /// </summary>
        private AbilityShow _pendingStrike;

        /// <summary>
        /// Хореограф, на конец цепочек которого подписан хэндлер
        /// </summary>
        private Choreographer _subscribed;

        /// <summary>
        /// Команда подготовки, запущенная последней; подготовки нет — <c>null</c>
        /// </summary>
        private string _prepared;

        /// <summary>
        /// Состояние View или удар запрошены и ещё не доиграны: их конца ждёт View. Пока так, подготовка не запускается,
        /// поэтому конец цепочки при снятом признаке — конец подготовки
        /// </summary>
        private bool _isAwaited;

        protected override void OnEnable()
        {
            _subscribed = choreographer;
            _subscribed.OnChainEnded += OnChainEnded;
            base.OnEnable();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            TimeController.RemoveCall(this);
            _pending = null;
            _isAwaited = false;
            _subscribed.OnChainEnded -= OnChainEnded;
            _subscribed = null;
        }

        protected override void Init()
        {
            base.Init();
            if (Data == null)
                return;
            BattleShowBus.OnAttackStarted += OnAttackStarted;
            BattleShowBus.OnPreparedChanged += SyncPrepared;
        }

        protected override void DeInit()
        {
            BattleShowBus.OnAttackStarted -= OnAttackStarted;
            BattleShowBus.OnPreparedChanged -= SyncPrepared;
            DropPendingStrike();
            EndStrike();
            _prepared = null;
            base.DeInit();
        }

        protected override void OnDataUpdated()
        {
        }

        /// <summary>
        /// Команда хореографу — в конце кадра; идущая цепочка перед ней останавливается. Пустая команда — ничего
        /// </summary>
        public void RunCommand(string command)
        {
            if (string.IsNullOrEmpty(command))
                return;
            // Команда снаружи сменяет подготовку: после неё подготовка запустится заново
            _prepared = null;
            _isAwaited = true;
            Request(command);
        }

        private void OnAttackStarted(AbilityShow show)
        {
            if (show.Caster != Data.Pawn)
                return;
            _prepared = null;
            _isAwaited = true;
            RequestStrike(show);
        }

        /// <summary>
        /// Сверить позу с готовящейся способностью: своя (ход этой пешки) — её команда; снята или чужая, а пешка
        /// готовилась — возврат. Состояние View или удар ещё не доиграны — ничего: сверка повторится по их концу
        /// </summary>
        private void SyncPrepared()
        {
            if (Data == null || _isAwaited)
                return;

            var ability = BattleShowBus.PreparedAbility;
            var mine = ability != null && BattleBus.CurrentTurn.Pawn == Data.Pawn;
            var command = mine ? PrepareOf(ability) : null;
            if (string.IsNullOrEmpty(command))
            {
                if (_prepared == null)
                    return;
                _prepared = null;
                Request(restCommand);
                return;
            }

            if (command == _prepared)
                return;
            _prepared = command;
            Request(command);
        }

        /// <summary>
        /// Поставить команду на запуск в конце кадра. Пустая команда или ждёт запуска неуправляемая цепочка — ничего
        /// </summary>
        private void Request(string command)
        {
            if (string.IsNullOrEmpty(command) || _pending != null && choreographer.IsUncontrolledCommand(_pending))
                return;
            DropPendingStrike();
            _pending = command;
            TimeController.Accumulate(Launch, this);
        }

        /// <summary>
        /// Поставить удар на запуск — после паузы <see cref="strikeDelay"/>: цели, выведенные к удару, успевают проиграть
        /// появление. Ждущую команду удар сменяет
        /// </summary>
        private void RequestStrike(AbilityShow show)
        {
            DropPendingStrike();
            // Запуск сменённой команды стоит в конце этого кадра — удар не должен уйти по нему раньше своей паузы
            TimeController.RemoveCall(this);
            _pending = CommandOf(show.AbilityId);
            _pendingStrike = show;
            if (strikeDelay > 0f)
                TimeController.Call(Launch, strikeDelay, this);
            else
                TimeController.Accumulate(Launch, this);
        }

        private void Launch()
        {
            // Ждущая команда снята, пока шла пауза
            if (_pending == null)
                return;
            // Идёт неуправляемая цепочка — команда отбрасывается целиком: ни останова, ни смены удара
            if (choreographer.IsUncontrolled)
            {
                DropPendingStrike();
                _pending = null;
                return;
            }

            var command = _pending;
            var strike = _pendingStrike;
            _pending = null;
            _pendingStrike = null;
            // Конец идущей цепочки — сейчас (прерывание), до смены удара: он не будет принят за конец новой
            choreographer.Stop();
            _strike = strike;
            choreographer.RunCommand(command);
            if (((IChoreographyStateView)choreographer).IsRunning)
                return;
            // Хореограф команду не принял и написал почему: конца цепочки не будет, ждать нечего
            _isAwaited = false;
            if (strike != null)
                FailStrike(command);
        }

        /// <summary>
        /// Хореограф не запустил удар — причину он уже написал в лог. Конца цепочки не будет: показ закрывается, поза
        /// завершается здесь
        /// </summary>
        /// <exception cref="InvalidOperationException">Всегда: цепочки удара у пешки нет или хореограф выключен</exception>
        private void FailStrike(string command)
        {
            var pawn = Data.Pawn;
            EndStrike();
            onChainCompleted.Invoke();
            throw new InvalidOperationException($"Пешка {pawn}: удар «{command}» не запущен.");
        }

        private void OnChainEnded(bool interrupted)
        {
            EndStrike();
            // Следующая команда уже ждёт запуска: кончилась прежняя цепочка, а ждут конца новой
            if (interrupted || _pending != null)
                return;
            if (!_isAwaited)
            {
                onPrepareCompleted.Invoke();
                return;
            }

            _isAwaited = false;
            onChainCompleted.Invoke();
            // Способность могли выбрать, пока состояние играло. Подготовка встаёт в конец кадра после View: перейдёт
            // пешка в новое состояние — его команда подготовку сменит
            SyncPrepared();
        }

        /// <summary>
        /// Снять удар, ждущий запуска: его анимации не будет — показ закрывается
        /// </summary>
        private void DropPendingStrike()
        {
            if (_pendingStrike == null)
                return;
            var show = _pendingStrike;
            _pendingStrike = null;
            _pending = null;
            BattleShowBus.Finish(show);
        }

        /// <summary>
        /// Шёл удар — его показ закрывается
        /// </summary>
        private void EndStrike()
        {
            if (_strike == null)
                return;
            var show = _strike;
            _strike = null;
            BattleShowBus.Finish(show);
        }

        private string CommandOf(string ability) => FindBind(ability)?.Command ?? attackCommand;

        private string PrepareOf(string ability)
        {
            var bind = FindBind(ability);
            return bind != null ? bind.Prepare : attackPrepareCommand;
        }

        /// <summary>
        /// Привязка способности с заданной командой удара; нет — <c>null</c>
        /// </summary>
        private Bind FindBind(string ability)
        {
            foreach (var bind in binds)
                if (bind.Ability == ability && !string.IsNullOrEmpty(bind.Command))
                    return bind;
            return null;
        }

#if UNITY_EDITOR
        /// <summary>Команды цепочек хореографа — для выпадашек команд; хореографа нет — пусто</summary>
        private ValueDropdownList<string> GetCommandItems()
        {
            var items = new ValueDropdownList<string>();
            if (choreographer != null)
                foreach (var command in choreographer.GetCommands())
                    items.Add(command, command);
            return items;
        }

        /// <summary>Команды цепочек хореографа и «—» (пусто) — для необязательных команд (подготовка)</summary>
        private ValueDropdownList<string> GetOptionalCommandItems()
        {
            var items = new ValueDropdownList<string> { { "—", string.Empty } };
            items.AddRange(GetCommandItems());
            return items;
        }

        /// <summary>Привязкам — ссылку на хэндлер: источник их выпадашек команд</summary>
        private void BindOwners()
        {
            foreach (var bind in binds)
                if (bind != null)
                    bind.EditorOwner = this;
        }
#endif
    }
}
