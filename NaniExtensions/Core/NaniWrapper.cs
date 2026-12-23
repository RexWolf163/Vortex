using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using Naninovel;
using Naninovel.UI;
using UnityEngine;
using Vortex.Core.Extensions.LogicExtensions;
using Vortex.Core.Extensions.ReactiveValues;
using Vortex.Core.SettingsSystem.Bus;
using Vortex.Sdk.Core.GameCore;
using Vortex.Unity.AppSystem.System.TimeSystem;
using UniTask = Cysharp.Threading.Tasks.UniTask;
#if UNITY_EDITOR
using UnityEditor;
using Vortex.Unity.Extensions;
#endif

namespace Vortex.NaniExtensions.Core
{
    public static partial class NaniWrapper
    {
        private static IAudioManager _audioManager;
        private static IStateManager _stateManager;
        private static ILocalizationManager _l10N;
        private static ICommunityLocalization _communityL10N;
        private static IScriptPlayer _scriptPlayer;
        private static IBackgroundManager _backgroundManager;
        private static ICharacterManager _characterManager;
        private static ITextPrinterManager _textPrinterManager;
        private static IChoiceHandlerManager _choiceHandlerManager;
        private static IUnlockableManager _unlockableManager;
        private static IUIManager _uiManager;
        private static ICustomVariableManager _variablesManager;
        private static IInputManager _inputManager;

        public static IAudioManager AudioManager => _audioManager ??= Engine.GetService<IAudioManager>();
        public static IStateManager StateManager => _stateManager ??= Engine.GetService<IStateManager>();

        public static ILocalizationManager L10N => _l10N ??= Engine.GetService<ILocalizationManager>();

        public static ICommunityLocalization CommunityL10N =>
            _communityL10N ??= Engine.GetService<ICommunityLocalization>();

        public static IScriptPlayer ScriptPlayer => _scriptPlayer ??= Engine.GetService<IScriptPlayer>();

        public static IBackgroundManager BackgroundManager =>
            _backgroundManager ??= Engine.GetService<IBackgroundManager>();

        public static ICharacterManager CharacterManager =>
            _characterManager ??= Engine.GetService<ICharacterManager>();

        public static ITextPrinterManager TextPrinterManager =>
            _textPrinterManager ??= Engine.GetService<ITextPrinterManager>();

        public static IChoiceHandlerManager ChoiceHandlerManager =>
            _choiceHandlerManager ??= Engine.GetService<IChoiceHandlerManager>();

        public static IUnlockableManager UnlockableManager =>
            _unlockableManager ??= Engine.GetService<IUnlockableManager>();

        public static IUIManager UIManager => _uiManager ??= Engine.GetService<IUIManager>();

        public static ICustomVariableManager VariablesManager =>
            _variablesManager ??= Engine.GetService<ICustomVariableManager>();

        public static IInputManager InputManager => _inputManager ??= Engine.GetService<IInputManager>();

        /// <summary>Держатели отключения ввода Naninovel (см. <see cref="MuteInput"/>)</summary>
        private static readonly MultiLock InputMute = new();

        /// <summary>Отключение применено: первый держатель пришёл при готовом движке</summary>
        private static bool _inputMuteApplied;

        /// <summary><c>ProcessInput</c> до отключения — возвращается при уходе последнего держателя</summary>
        private static bool _processInputBeforeMute;

        /// <summary>
        /// Nani script player Запущен
        /// </summary>
        public static event Action OnNaniStart;

        /// <summary>
        /// Nani script player Остановился и не ожидается Choice или иных действий 
        /// </summary>
        public static event Action OnNaniStop;

        private static bool _isPlaying;

        /// <summary>
        /// Назначена отложенная проверка останова. Гасит ложный OnNaniStop на @if/goto/смене скрипта:
        /// ScriptPlayer.Resume() синхронно делает Stop()→OnPlay в одном кадре, поэтому решение об останове
        /// откладываем на кадр и перепроверяем <see cref="NaniIsPlaying"/> (см. ConfirmStopDeferred).
        /// </summary>
        private static bool _stopPending;

        /// <summary>Owner-ключ для дебаунса SaveGlobal по родному останову скрипта (см. <see cref="OnNativeStopSave"/>).</summary>
        private static readonly object SaveGlobalOwner = new();

        /// <summary>
        /// Сцена восстановлена из сейва: проигрывание начато с сохранённой позиции (поднимает только
        /// <see cref="PlayHeld"/> с <c>restored</c>). Подписчики вызываются по одному, исключение одного не мешает
        /// остальным.
        /// </summary>
        public static event Action OnSceneRestored;

        [RuntimeInitializeOnLoadMethod]
        private static void Init()
        {
            GameController.OnNewGame -= OnNewGame;
            GameController.OnLoadGame -= OnLoadGame;
            GameController.OnGameStateChanged -= OnStateChanged;
            GameController.OnNewGame += OnNewGame;
            GameController.OnLoadGame += OnLoadGame;
            GameController.OnGameStateChanged += OnStateChanged;
        }

        private static void OnStateChanged()
        {
            var state = GameController.GetState();
            switch (state)
            {
                case GameStates.Off:
                case GameStates.Win:
                case GameStates.Fail:
                    // Граница сессии первой: Stop поднимает OnStop, и при ещё занятом шлюзе OnScriptEvent счёл бы
                    // плеер играющим (ложный OnNaniStart, залипший _isPlaying)
                    EndSession();
                    ScriptPlayer.Stop();
                    ResetNani();
                    ResetChain();
                    ClearPlayingFlags();
                    break;
                case GameStates.Loading:
                    _loadResetPending = true;
                    break;
                case GameStates.Play:
                    // Переход Loading → Play — строго раньше подписчиков OnLoadGame и после готовности движка:
                    // сброс здесь не зависит от порядка подписки и не отберёт шлюз у восстановленного квеста.
                    // Подписчики смены состояния не изолированы — исключение не должно сорвать загрузку
                    try
                    {
                        EnsureLoadReset();
                    }
                    catch (Exception exception)
                    {
                        Debug.LogException(exception);
                    }

                    break;
                case GameStates.Paused:
                    UIManager.GetUI<IBacklogUI>()?.Hide();
                    break;
            }
        }

        private static void OnNewGame()
        {
            EndSession();
            ScriptPlayer.Stop();
            // Чистый baseline плеера, как на загрузке (OnLoadGame): Stop() только обрывает цикл проигрывания, а
            // выполняющиеся команды, ожидание ввода, авто- и скип-режим остаются от прошлой сессии. Выход из игры
            // посреди сценария (ExitGame → Off → Stop) оставлял висеть команду, и новая игра стартовала с «лежащим»
            // плеером: клик не продолжал, двигал только скип. Движок здесь готов (OnNewGame после WaitForSessionServices)
            ScriptPlayer.ResetService();
            // ResetService стек возвратов @gosub не трогает — точка прошлой сессии попала бы в снимок позиции
            ScriptPlayer.GosubReturnSpots.Clear();
            ResetNani();
            VariablesManager.ResetAllVariables();
            ResetChain();
            ClearPlayingFlags();
        }

        /// <summary>
        /// Граница сессии гасит «играет» — последней, после остановки плеера и скрытия выбора: иначе видимый выбор при
        /// <c>Stop</c> оставлял флаг поднятым (отложенный останов не назначался или гасился занятым шлюзом), и следующий
        /// старт не поднимал <see cref="OnNaniStart"/>. Если до границы играло — <see cref="OnNaniStop"/> на следующем
        /// кадре (синхронно — подписчики записали бы переменные до их применения), без сброса цепочки: её к тому
        /// времени мог выставить координатор восстановления.
        /// </summary>
        private static void ClearPlayingFlags()
        {
            var wasPlaying = _isPlaying;
            _isPlaying = false;
            _stopPending = false;
            RefreshSaveLock();
            if (wasPlaying)
                RaiseStopAfterBoundary().Forget();
        }

        private static async UniTask RaiseStopAfterBoundary()
        {
            await UniTask.NextFrame();
            if (!Engine.Initialized || _isPlaying)
                return;
            if (Settings.Data().DebugMode)
                Debug.Log("Nani Is Stopped (session boundary)");
            OnNaniStop?.Invoke();
        }

        // Сброс при загрузке выполняется на переходе в Play (EnsureLoadReset) — здесь пустой вызов: флаг уже снят
        private static void OnLoadGame() => EnsureLoadReset();

        public static void ResetNani()
        {
            ScriptPlayer.OnPlay -= OnScriptEvent;
            ScriptPlayer.OnStop -= OnScriptEvent;
            ScriptPlayer.OnStop -= OnNativeStopSave;

            AudioManager.StopAllBgm();
            AudioManager.StopAllSfx();
            AudioManager.StopVoice();

            UIManager.GetUI<IBacklogUI>()?.Hide();
            UIManager.GetUI<IBacklogUI>()?.Clear();


            var bgs = BackgroundManager.Actors;
            var tween = new Tween(0);
            foreach (var actor in bgs)
                actor.ChangeVisibility(false, tween);
            var actors = CharacterManager.Actors;
            foreach (var actor in actors)
                actor.ChangeVisibility(false, tween);
            var textPrinterActors = TextPrinterManager.Actors;
            foreach (var actor in textPrinterActors)
                actor.ChangeVisibility(false, tween);
            var choiceHandlerActors = ChoiceHandlerManager.Actors;
            foreach (var actor in choiceHandlerActors)
            {
                var choices = actor.Choices.ToArray();
                foreach (var choice in choices)
                    actor.RemoveChoice(choice.Id);

                actor.ChangeVisibility(false, tween);
            }

            ChoiceHandlerManager.ResetService();

            /*
            try
            {
                ScriptPlayer.Stop();
                ScriptPlayer.ResetService();
            }
            catch (Exception ex)
            {
                if (Settings.Data().DebugMode)
                    Debug.LogException(ex);
            }
            */

            ScriptPlayer.OnPlay += OnScriptEvent;
            ScriptPlayer.OnStop += OnScriptEvent;
            ScriptPlayer.OnStop += OnNativeStopSave;
        }

        /// <summary>
        /// Родной останов скрипта → сохранить глобал (в т.ч. реестр прочитанных строк для промотки).
        /// Через <see cref="TimeController.Accumulate{T}"/> — коалесит частые/транзиентные стопы (@if/goto,
        /// смена скрипта дают Stop→Resume в кадре) в одну запись на конец кадра. Не идеал, но с дебаунсом.
        /// </summary>
        private static void OnNativeStopSave(Script _) =>
            TimeController.Accumulate(SaveGlobalDeferred, SaveGlobalOwner);

        private static void SaveGlobalDeferred()
        {
            // Флаш аккумулятора мог прийти после уничтожения движка (teardown/выход из плей-мода) — не трогаем.
            if (Engine.Initialized)
                StateManager.SaveGlobal().Forget();
        }

        private static void OnScriptEvent(Script obj)
        {
            var playing = NaniIsPlaying();
            var wasPlaying = _isPlaying;
            if (playing)
                _isPlaying = true;
            // До оповещений и на каждом событии: останов, даже ложный, гасит «сохранение с позицией допустимо»
            RefreshSaveLock();
            if (playing)
            {
                // Старт/возобновление — мгновенно. Заодно снимаем отложенный останов: если это был
                // транзиент (Resume: Stop→OnPlay в одном кадре), OnPlay гасит назначенную проверку.
                _stopPending = false;
                if (wasPlaying)
                    return;
                if (Settings.Data().DebugMode)
                    Debug.Log("Nani Is Run");
                OnNaniStart?.Invoke();
                return;
            }

            // Останов может быть ложным (@if/goto/смена скрипта уводят в Resume, а тот синхронно зовёт
            // Stop() перед пересозданием playRoutine). Не стреляем сразу — подтверждаем через кадр.
            if (!_isPlaying || _stopPending)
                return;
            _stopPending = true;
            ConfirmStopDeferred().Forget();
        }

        /// <summary>
        /// Подтверждение останова на следующем кадре. К этому моменту Resume уже пересоздал playRoutine
        /// (Playing снова true) — значит останов был транзиентным и глушится. Реальный останов
        /// (Stop() без последующего Resume) остаётся false и порождает OnNaniStop.
        /// </summary>
        private static async UniTask ConfirmStopDeferred()
        {
            await UniTask.NextFrame();

            // Движок мог быть уничтожен (выход из плей-мода) — кешированные сервисы протухли. Считаем
            // останов состоявшимся: сбрасываем оба флага, чтобы следующий реальный старт поднял OnNaniStart.
            if (!Engine.Initialized)
            {
                _stopPending = false;
                _isPlaying = false;
                RefreshSaveLock();
                ResetChain();
                return;
            }

            if (!_stopPending) // сняли встречным OnPlay в том же кадре — это был не останов
                return;
            _stopPending = false;
            if (NaniIsPlaying()) // playRoutine пересоздан — возобновились, останова нет
            {
                RefreshSaveLock();
                return;
            }

            _isPlaying = false;
            RefreshSaveLock();
            if (Settings.Data().DebugMode)
                Debug.Log("Nani Is Stopped");
            // До оповещения: подписчик может синхронно запустить новую цепочку (галерея), и сброс после Invoke стёр бы её
            ResetChain();
            OnNaniStop?.Invoke();
        }

        /// <summary>
        /// Единая точка запуска скрипта: сериализует запуски между собой. Пока один вызов не прошёл путь
        /// «<c>Load</c> → <c>Play</c>», остальные ждут на шлюзе.
        ///
        /// Зачем. <c>LoadAndPlay</c> — это <c>await IScriptLoader.Load(path)</c> плюс <c>ScriptPlayer.Play(path)</c>,
        /// и между ними асинхронное окно: внутри <c>Load</c> идёт preload акторов (инстанцирование префабов,
        /// загрузка аппиренсов) — десятки кадров. В этом окне <c>ScriptPlayer.Playing</c> ещё <c>false</c>, то есть
        /// плеер выглядит свободным. Очередной <c>Load</c> отпускает ресурсы, подготовленные предыдущим (при
        /// <c>ResourcePolicy.Conservative</c> — текущая настройка проекта — выгружаются прежние списки загруженного; при
        /// <c>Optimistic</c> — <c>UnloadAll()</c>). Первый вызов доходит до <c>Play</c> и падает на
        /// «Failed to get '&lt;path&gt;' resource of type 'Naninovel.Script': not loaded».
        ///
        /// Шлюз учтён в <see cref="NaniIsPlaying"/>, поэтому ждущие «пока Нани освободится» (напр. RunNaniScript)
        /// не проскакивают в это окно. Шлюзом владеет билет (<see cref="NaniStartTicket"/>); тот же шлюз берут
        /// координатор восстановления и шов (<see cref="TryAcquireStartGate"/>).
        ///
        /// Границы: лок держит запуски через этот метод и держателей билета; запуски мимо шлюза (<c>LoadAndPlay</c>
        /// напрямую) — вне модели. Граница сессии (Off/Win/Fail, новая игра, сброс при загрузке) отбирает шлюз и
        /// меняет эпоху: запуск, начатый до неё, <c>Play</c> не вызывает (предупреждение в лог), ждущий на шлюзе
        /// выходит без запуска. Окончания идущих <c>Load</c> ждут уже под своим билетом (<see cref="LoadHeld"/>):
        /// устаревший <c>Load</c> переживает границу сессии, а параллельный <c>Load</c> — тот самый сбой
        /// «not loaded». Ограничение: пока идёт это ожидание, отмена токеном запуск не прерывает (как и уже начатый
        /// <c>Load</c>).
        /// </summary>
        /// <param name="path">Ресурсный путь скрипта Naninovel (не путь ассета).</param>
        /// <param name="beforeLoad">Подготовка, выполняемая ПОСЛЕ захвата шлюза и ДО <c>Load</c> (например
        /// <c>ResetService</c> у галереи) — вне шлюза она порвала бы чужой цикл Load→Play.</param>
        /// <param name="token">Отменяет ожидание шлюза; уже начатый <c>Load</c> не прерывает.</param>
        /// <param name="savePosition">Цепочка запускается с сохранением позиции: состояние цепочки получает отметку,
        /// источник и копию переменных Naninovel на момент запуска (снимается после <paramref name="beforeLoad"/>).
        /// Без флага источник и переменные пусты.</param>
        /// <param name="sourceQuestGuid">GUID квеста-источника; пусто — источника-квеста нет (свой механизм
        /// разработчика). Без флага не учитывается.</param>
        /// <param name="sourceWaitStopOrdinal">Номер (0-based) ловящей корень <c>WaitStopNaniScript</c> среди
        /// <c>WaitStop</c> квеста-источника; −1 — нет. Без флага не учитывается.</param>
        /// <remarks>
        /// Новые параметры стоят после <paramref name="token"/>, чтобы не сломать позиционные вызовы, — передавать их
        /// только именованными. Состояние цепочки ставится до <c>Load</c> и не сбрасывается, если загрузка
        /// бросила: до следующего запуска или сброса (новая игра, загрузка, выход из сессии, останов) остаётся
        /// состояние неигравшей цепочки — так же, как и корень раньше.
        /// </remarks>
        public static async UniTask PlayScript(string path, Action beforeLoad = null,
            CancellationToken token = default, bool savePosition = false, string sourceQuestGuid = null,
            int sourceWaitStopOrdinal = -1)
        {
            if (path.IsNullOrWhitespace())
            {
                Debug.LogError("[NaniWrapper] PlayScript: пустой путь скрипта.");
                return;
            }

            // Кооперативный лок: между проверкой и захватом нет await, а весь код Naninovel живёт на главном
            // потоке — гонки за шлюз здесь нет. Эпоха запоминается до ожидания: ждавший через границу сессии
            // не запускается в новой
            var epoch = _sessionEpoch;
            // Идущие Load ждутся под билетом (LoadHeld): шлюз занят всё ожидание, и другие стартеры видят Нани занятой
            while (_gateOwner != null)
            {
                if (token.IsCancellationRequested)
                    return;
                if (epoch != _sessionEpoch)
                {
                    Debug.LogWarning($"[NaniWrapper] PlayScript «{path}»: запуск ждал шлюз через границу сессии — отменён.");
                    return;
                }

                await UniTask.Yield();
            }

            if (epoch != _sessionEpoch)
            {
                Debug.LogWarning($"[NaniWrapper] PlayScript «{path}»: запуск ждал шлюз через границу сессии — отменён.");
                return;
            }

            var ticket = new NaniStartTicket();
            SetGateOwner(ticket);
            try
            {
                beforeLoad?.Invoke();
                // beforeLoad мог синхронно поднять границу сессии — тогда цепочку не ставим
                if (!HoldsStartGate(ticket))
                {
                    Debug.LogWarning($"[NaniWrapper] PlayScript «{path}»: граница сессии при подготовке — запуск отменён.");
                    return;
                }
                // Новая цепочка с начала — без точек возврата: оставшиеся от прерванного @gosub увели бы @return в
                // чужой сценарий и попали бы в снимок позиции
                ScriptPlayer.GosubReturnSpots.Clear();
                // До Load: ждущие гейты (WaitStopNaniScript) сравнивают корень уже в окне Load→Play
                ReplaceChain(path, savePosition, sourceQuestGuid, sourceWaitStopOrdinal,
                    savePosition ? VariablesManager.Variables.ToArray() : null);
                if (!await LoadHeld(ticket, path))
                {
                    Debug.LogWarning($"[NaniWrapper] PlayScript «{path}»: граница сессии во время загрузки — Play не вызван.");
                    return;
                }

                PlayHeld(ticket, path, 0, false);
            }
            finally
            {
                // Снимаем свой шлюз и на исключении: иначе одна упавшая загрузка заблокировала бы запуски до границы
                // сессии. Чужой (после границы сессии) не трогаем
                ReleaseStartGate(ticket);
            }
        }

        /// <summary>
        /// Отключить ввод Naninovel, пока держит хотя бы один держатель. Нужен вводу текста: Naninovel подписан на
        /// экшены ввода напрямую, заглушки шины ввода его не перекрывают, а блокирующий UI Naninovel не глушит
        /// Submit/Cancel/Delete — у них в конфигурации <c>AlwaysProcess</c>.
        ///
        /// Костыль: отключение — общий флаг <see cref="IInputManager.ProcessInput"/>, у которого нет владельца.
        /// Первый держатель запоминает значение и выключает флаг, последний — возвращает запомненное. Ограничения:
        /// <list type="bullet">
        /// <item>флаг входит в состояние игры Naninovel — сохранение игры во время отключения запишет <c>false</c>;</item>
        /// <item>загрузка сейва или <c>@processInput</c> во время отключения меняют флаг, а уход последнего держателя
        /// перезапишет их значение запомненным;</item>
        /// <item>держатель, пришедший до готовности движка, ничего не отключает.</item>
        /// </list>
        /// </summary>
        /// <param name="holder">Ключ держателя; отпустить — <see cref="UnmuteInput"/> с тем же ключом</param>
        public static void MuteInput(object holder)
        {
            var wasLocked = InputMute.IsLocked.Value;
            InputMute.Lock(holder);
            if (wasLocked || !InputMute.IsLocked.Value || !Engine.Initialized)
                return;

            _processInputBeforeMute = InputManager.ProcessInput;
            InputManager.ProcessInput = false;
            _inputMuteApplied = true;
        }

        /// <summary>
        /// Отпустить отключение ввода Naninovel. Ушёл последний держатель — <c>ProcessInput</c> возвращается к
        /// значению до отключения. Держатель, который не отключал, ничего не меняет
        /// </summary>
        public static void UnmuteInput(object holder)
        {
            var wasLocked = InputMute.IsLocked.Value;
            InputMute.Unlock(holder);
            if (!wasLocked || InputMute.IsLocked.Value || !_inputMuteApplied)
                return;

            _inputMuteApplied = false;
            // Движок уничтожен (выход из плей-мода) — возвращать флаг некому
            if (Engine.Initialized)
                InputManager.ProcessInput = _processInputBeforeMute;
        }

        public static bool NaniIsPlaying()
        {
            // Шлюз занят (запуск в процессе или восстановление): плеер может быть не Playing, но путь занят —
            // иначе ожидающие свободной Нани стартуют свой запуск и обрушат текущий (см. PlayScript).
            if (_gateOwner != null)
                return true;

            // Проверяем ВСЕ хэндлеры выбора: кроме стандартного бывают кастомные (`@choice handler:X`) —
            // порядок актёров зависит от того, кто создан раньше, и видимым может быть не первый.
            var choiceManager = ChoiceHandlerManager;
            if (choiceManager?.Actors != null
                && choiceManager.Actors.Any(actor => choiceManager.GetActorState(actor.Id).Visible))
                return true;

            return ScriptPlayer is { Playing: true };
        }

#if UNITY_EDITOR
        /// <summary>
        /// Editor-only: собирает список всех id персонажей из всех <see cref="CharactersConfiguration"/>-ассетов проекта.
        /// Используется как источник для <c>[ValueDropdown]</c> в хэндлерах, привязанных к ключу персонажа Naninovel.
        /// </summary>
        public static List<string> GetNaniCharacters()
        {
            var result = new List<string>();
            var guids = AssetDatabase.FindAssets("t:CharactersConfiguration");

            if (guids.Length == 0)
                return result;

            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var config = AssetDatabase.LoadAssetAtPath<CharactersConfiguration>(path);
                if (config != null && config.Metadata != null)
                    result.AddRange(config.Metadata.GetAllIds());
            }

            return result;
        }

        /// <summary>
        /// Editor-only: возвращает список имён предопределённых переменных Naninovel
        /// из <see cref="CustomVariablesConfiguration"/>. Источник для <c>[ValueDropdown]</c> в хэндлерах,
        /// которым нужен выбор Nani-переменной.
        /// </summary>
        public static List<string> GetNaniVariables()
        {
            var result = new List<string>();
            var config = AssetDatabaseExt.GetSingletonAsset<CustomVariablesConfiguration>();
            if (config != null && config.PredefinedVariables != null)
                result.AddRange(config.PredefinedVariables.Select(customVar => customVar.Name));

            return result;
        }
#endif
    }
}