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
    public static class NaniWrapper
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
        /// Шлюз запуска скрипта захвачен: <c>Load</c> уже идёт, <c>Play</c> ещё не вызван (см. <see cref="PlayScript"/>).
        /// </summary>
        private static bool _starting;

        /// <summary>
        /// Идёт запуск скрипта через <see cref="PlayScript"/> — плеер ещё не <c>Playing</c>, но занимать его нельзя.
        /// Учитывается в <see cref="NaniIsPlaying"/>.
        /// </summary>
        public static bool IsStartingScript => _starting;

        /// <summary>
        /// Корень цепочки сценариев: путь, с которым последний раз запускали сценарий через шлюз
        /// <see cref="PlayScript"/>. Переходы <c>@goto</c>/<c>@gosub</c>/<c>@return</c> (в том числе из выбора) корень не
        /// меняют — сценарии, куда они увели, считаются продолжением той же цепочки. Сбрасывается в <c>null</c> при новой
        /// игре, загрузке и выходе из сессии.
        /// </summary>
        /// <remarks>
        /// Запуски мимо шлюза (<c>LoadAndPlay</c> напрямую — инструменты редактора, меню Naninovel, консоль) корень не
        /// меняют и неотличимы от перехода: для корня они вне модели. Значение говорит, чем запущена цепочка, а не что
        /// играет сейчас — играет ли что-то, смотреть <see cref="NaniIsPlaying"/>.
        /// </remarks>
        public static string ChainRootScript { get; private set; }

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
                    ScriptPlayer.Stop();
                    ResetNani();
                    ChainRootScript = null;
                    break;
                case GameStates.Paused:
                    UIManager.GetUI<IBacklogUI>()?.Hide();
                    break;
            }
        }

        private static void OnNewGame()
        {
            ScriptPlayer.Stop();
            // Чистый baseline плеера, как на загрузке (OnLoadGame): Stop() только обрывает цикл проигрывания, а
            // выполняющиеся команды, ожидание ввода, авто- и скип-режим остаются от прошлой сессии. Выход из игры
            // посреди сценария (ExitGame → Off → Stop) оставлял висеть команду, и новая игра стартовала с «лежащим»
            // плеером: клик не продолжал, двигал только скип. Движок здесь готов (OnNewGame после WaitForSessionServices)
            ScriptPlayer.ResetService();
            ResetNani();
            VariablesManager.ResetAllVariables();
            ChainRootScript = null;
        }

        private static void OnLoadGame()
        {
            ScriptPlayer.Stop();
            // Чистый baseline плеера ТОЛЬКО на загрузке (не в общем ResetNani — там валилось на teardown-путях).
            // Движок здесь гарантированно готов (OnLoadGame после WaitForSessionServices/Engine.Initialized),
            // поэтому Dynamic-выгруженный скрипт корректно перезагрузится следующим LoadAndPlay — фикс «script not loaded»
            // на сценарии «проиграл → Нани выгрузила → загрузка сейва без рестарта движка». Паттерн Stop()+ResetService()
            // — как в GalleryController.StopCutscene.
            ScriptPlayer.ResetService();
            ResetNani();
            ChainRootScript = null;
        }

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
            if (playing)
            {
                // Старт/возобновление — мгновенно. Заодно снимаем отложенный останов: если это был
                // транзиент (Resume: Stop→OnPlay в одном кадре), OnPlay гасит назначенную проверку.
                _stopPending = false;
                if (_isPlaying)
                    return;
                _isPlaying = true;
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
                return;
            }

            if (!_stopPending) // сняли встречным OnPlay в том же кадре — это был не останов
                return;
            _stopPending = false;
            if (NaniIsPlaying()) // playRoutine пересоздан — возобновились, останова нет
                return;

            _isPlaying = false;
            if (Settings.Data().DebugMode)
                Debug.Log("Nani Is Stopped");
            OnNaniStop?.Invoke();
        }

        /// <summary>
        /// Единая точка запуска скрипта: сериализует запуски между собой. Пока один вызов не прошёл путь
        /// «<c>Load</c> → <c>Play</c>», остальные ждут на шлюзе.
        ///
        /// Зачем. <c>LoadAndPlay</c> — это <c>await IScriptLoader.Load(path)</c> плюс <c>ScriptPlayer.Play(path)</c>,
        /// и между ними асинхронное окно: внутри <c>Load</c> идёт preload акторов (инстанцирование префабов,
        /// загрузка аппиренсов) — десятки кадров. В этом окне <c>ScriptPlayer.Playing</c> ещё <c>false</c>, то есть
        /// плеер выглядит свободным. При <c>ResourcePolicy.Optimistic</c> (текущая настройка проекта) очередной
        /// <c>Load</c> начинается с <c>UnloadAll()</c>, который отпускает держателей ассета, уже подготовленного
        /// первым вызовом. Первый доходит до <c>Play</c> и падает на
        /// «Failed to get '&lt;path&gt;' resource of type 'Naninovel.Script': not loaded».
        ///
        /// Шлюз учтён в <see cref="NaniIsPlaying"/>, поэтому ждущие «пока Нани освободится» (напр. RunNaniScript)
        /// не проскакивают в это окно.
        ///
        /// Границы: лок держит только запуски, идущие через этот метод. Сбросы плеера извне — из
        /// <see cref="OnLoadGame"/> (<c>ScriptPlayer.ResetService()</c>) и <see cref="OnStateChanged"/>
        /// (Off/Win/Fail) — синхронные и шлюз не ждут; загрузка сейва или выход из сессии ровно в окне
        /// Load→Play по-прежнему способны оборвать запуск.
        /// </summary>
        /// <param name="path">Ресурсный путь скрипта Naninovel (не путь ассета).</param>
        /// <param name="beforeLoad">Подготовка, выполняемая ПОСЛЕ захвата шлюза и ДО <c>Load</c> (например
        /// <c>ResetService</c> у галереи) — вне шлюза она порвала бы чужой цикл Load→Play.</param>
        /// <param name="token">Отменяет ожидание шлюза; уже начатый <c>Load</c> не прерывает.</param>
        public static async UniTask PlayScript(string path, Action beforeLoad = null,
            CancellationToken token = default)
        {
            if (path.IsNullOrWhitespace())
            {
                Debug.LogError("[NaniWrapper] PlayScript: пустой путь скрипта.");
                return;
            }

            // Кооперативный лок: между проверкой и захватом нет await, а весь код Naninovel живёт на главном
            // потоке — гонки за флаг здесь нет.
            while (_starting)
            {
                if (token.IsCancellationRequested)
                    return;
                await UniTask.Yield();
            }

            _starting = true;
            try
            {
                beforeLoad?.Invoke();
                // До Load: ждущие гейты (WaitStopNaniScript) сравнивают корень уже в окне Load→Play
                ChainRootScript = path;
                await ScriptPlayer.LoadAndPlay(path);
            }
            finally
            {
                // Снимаем шлюз и на исключении: иначе одна упавшая загрузка навсегда заблокировала бы запуски.
                _starting = false;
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
            // Запуск в процессе: Load идёт, Play ещё не вызван. Плеер не Playing, но путь занят —
            // иначе ожидающие свободной Нани стартуют свой LoadAndPlay и обрушат текущий (см. PlayScript).
            if (_starting)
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