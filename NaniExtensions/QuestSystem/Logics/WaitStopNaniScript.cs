using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Naninovel;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Core.Extensions.LogicExtensions;
using Vortex.NaniExtensions.Core;
using Vortex.Sdk.Quests.QuestsLogics;
#if UNITY_EDITOR
using Vortex.Unity.DataTestsSystem.SelfCheck;
#endif

namespace Vortex.NaniExtensions.QuestSystem.Logics
{
    [Serializable]
    public class WaitStopNaniScript : QuestLogic
#if UNITY_EDITOR
        , ISelfCheck
#endif
    {
        [InfoBox(
            "Если поле пустое - остановка текущего скрипта. Иначе проверяет запущен ли указанный скрипт и если нет - выполняется сразу, если да - ждет остановки")]
        // Путь реестра Naninovel, а не ссылка на ассет Script — см. RunNaniScript: ссылка после выгрузки ассета
        // Naninovel'ом становится Unity fake-null и ложно читалась бы как «поле пустое».
        [SerializeField, ResourcePopup(ScriptsConfiguration.DefaultPathPrefix)]
        // Имя метода строкой, не nameof: FindScript только в редакторе
        [InlineButton("FindScript", "Find", ShowIf = "@!string.IsNullOrEmpty(scriptPath)")]
        private string scriptPath;

        [SerializeField, ShowIf("@!string.IsNullOrEmpty(scriptPath)")]
        [Tooltip("Ждать и сценарии, в которые указанный ушёл через @goto/@gosub/@return (в том числе из выбора): " +
                 "цепочка, запущенная им через NaniWrapper.PlayScript. Выключено — гейт проходится, как только " +
                 "играет другой файл.")]
        private bool waitSubScripts = true;

        /// <summary>
        /// Путь ожидаемого сценария в реестре Naninovel; пусто — ждать остановки любого текущего сценария. Читают
        /// вычисление источника цепочки при запуске, координатор восстановления, шов применения сейва и Data Tests.
        /// </summary>
        public string ScriptPath => scriptPath;

        /// <summary>
        /// Ждать ли и сценарии, в которые указанный ушёл переходами (цепочка, запущенная им через шлюз). При пустом
        /// <see cref="ScriptPath"/> значения не имеет.
        /// </summary>
        public bool WaitSubScripts => waitSubScripts;

        private bool _isRun;

        private IChoiceHandlerManager _choiceManager;

        private IChoiceHandlerManager ChoiceManager =>
            _choiceManager ??= Engine.GetServiceOrErr<IChoiceHandlerManager>();

        public override async Cysharp.Threading.Tasks.UniTask<bool> Run(CancellationToken token)
        {
            // Пустое поле — ждать остановки текущего сценария; ничего не играет — гейт проходится сразу (цикл ниже
            // не входит). Раньше здесь стоял ранний выход при PlayedScript != null: Naninovel не обнуляет PlayedScript
            // ни во время игры, ни после конца сценария, поэтому гейт с пустым полем проходил, не дожидаясь остановки.
            //
            // Состояние пересчитывается только по событиям, а не в цикле: подтверждённый останов (OnNaniStop) и смена
            // сценария (ScriptPlayer.OnPlay — переход или чужой запуск через шлюз). Опрос NaniIsPlaying в цикле поймал бы
            // многокадровое окно загрузки сценария при переходе из выбора, где плеер ещё не играет.
            var player = NaniWrapper.ScriptPlayer;
            NaniWrapper.OnNaniStop += Refresh;
            player.OnPlay += OnPlayed;
            _isRun = IsTracked();
            try
            {
                while (_isRun)
                {
                    await UniTask.Delay(100, cancellationToken: token);
                }

                return true;
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
            finally
            {
                _isRun = false;
                NaniWrapper.OnNaniStop -= Refresh;
                player.OnPlay -= OnPlayed;
            }

            return true;
        }

        private void OnPlayed(Script _) => Refresh();

        private void Refresh() => _isRun = IsTracked();

        /// <summary>
        /// Идёт ли ожидаемый сценарий. Пустое поле — любой. Иначе — указанный файл; с <see cref="waitSubScripts"/> —
        /// и любой файл цепочки, запущенной указанным через шлюз (<see cref="NaniWrapper.ChainRootScript"/>).
        /// Запуск указанного через шлюз, ещё не дошедший до Play, тоже считается: в окне Load→Play играет прежний файл.
        /// </summary>
        private bool IsTracked()
        {
            if (!NaniWrapper.NaniIsPlaying())
                return false;
            if (string.IsNullOrEmpty(scriptPath))
                return true;

            var rootIsOurs = SamePath(NaniWrapper.ChainRootScript, scriptPath);
            if (rootIsOurs && (waitSubScripts || NaniWrapper.IsStartingScript))
                return true;

            var played = NaniWrapper.ScriptPlayer.PlayedScript;
            return played != null && SamePath(played.Path, scriptPath);
        }

        /// <summary>
        /// Ловит ли логика цепочку с корнем <paramref name="root"/>: путь пуст (любой сценарий) или путь совпадает с
        /// корнем без учёта регистра и включено «ждать переходы». Один предикат для вычисления источника при запуске,
        /// координатора восстановления, шва и Data Tests; на ожидание (<see cref="IsTracked"/>) не влияет.
        /// </summary>
        public bool CatchesRoot(string root) =>
            string.IsNullOrEmpty(scriptPath) || waitSubScripts && SamePath(root, scriptPath);

        /// <summary>
        /// Номер (0-based) первой после <paramref name="afterIndex"/> логики <see cref="WaitStopNaniScript"/>, ловящей
        /// корень (<see cref="CatchesRoot"/>), — среди ВСЕХ <see cref="WaitStopNaniScript"/> списка, включая стоящие до
        /// <paramref name="afterIndex"/>: первая <c>WaitStop</c> квеста — 0. Нет такой — −1. Единственное правило счёта
        /// для писателя источника и его читателей.
        /// </summary>
        /// <param name="logics">Логики квеста по порядку</param>
        /// <param name="afterIndex">Индекс логики, после которой искать (сама не проверяется)</param>
        /// <param name="root">Корень цепочки</param>
        public static int FindCatchingOrdinal(IReadOnlyList<QuestLogic> logics, int afterIndex, string root)
        {
            var ordinal = -1;
            for (var i = 0; i < logics.Count; i++)
            {
                if (logics[i] is not WaitStopNaniScript waitStop)
                    continue;
                ordinal++;
                if (i > afterIndex && waitStop.CatchesRoot(root))
                    return ordinal;
            }

            return -1;
        }

        /// <summary>
        /// Логика сейчас ждёт (идёт её <c>Run</c> и ожидаемый сценарий играет). Читает координатор восстановления:
        /// квест действительно стоит на этой логике.
        /// </summary>
        internal bool IsWaiting => _isRun;

        /// <summary>
        /// Индекс в <paramref name="logics"/> <paramref name="ordinal"/>-й (0-based) <see cref="WaitStopNaniScript"/> —
        /// тот же счёт, что у <see cref="FindCatchingOrdinal"/>. Нет такой или номер отрицательный — −1.
        /// </summary>
        internal static int FindWaitStopLogicIndex(IReadOnlyList<QuestLogic> logics, int ordinal)
        {
            if (ordinal < 0)
                return -1;
            var count = -1;
            for (var i = 0; i < logics.Count; i++)
            {
                if (logics[i] is not WaitStopNaniScript)
                    continue;
                count++;
                if (count == ordinal)
                    return i;
            }

            return -1;
        }

        // Пути реестра сравниваются без учёта регистра — как это делает сам Naninovel при @goto
        private static bool SamePath(string a, string b) =>
            !string.IsNullOrEmpty(a) && string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

#if UNITY_EDITOR
        // Кнопка «Find» у поля: выделить ассет сценария в окне Project
        private void FindScript() => NaniScriptPathCheck.Find(scriptPath);

        protected override string GetEditorLabel() =>
            $"Wait Stopping NaniScript {(string.IsNullOrEmpty(scriptPath) ? "[NOT SET]" : scriptPath)}" +
            (!string.IsNullOrEmpty(scriptPath) && waitSubScripts ? " (+ переходы)" : string.Empty);

        /// <summary>
        /// Самопроверка для Data Tests (через владельца — <c>QuestPreset</c>): путь в пустоту. Пустой путь — норма
        /// («остановка текущего скрипта»).
        /// </summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>();
            NaniScriptPathCheck.AddIfMissing(issues, nameof(scriptPath), scriptPath);
            return issues;
        }
#endif
    }
}
