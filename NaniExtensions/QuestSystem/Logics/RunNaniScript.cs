using System;
using System.Threading;
using Naninovel;
using UnityEngine;
using Vortex.NaniExtensions.Core;
using Vortex.NaniExtensions.NaniScriptLinks;
using Vortex.Sdk.Quests.QuestsLogics;
#if UNITY_EDITOR
using System.Collections.Generic;
using Vortex.Unity.DataTestsSystem.SelfCheck;
#endif

namespace Vortex.NaniExtensions.QuestSystem.Logics
{
    [Serializable]
    public class RunNaniScript : QuestLogic, INaniScriptLaunch
#if UNITY_EDITOR
        , ISelfCheck
#endif
    {
        // Путь реестра Naninovel (от Scenario Root, без расширения), а не ссылка на ассет Script: Naninovel грузит
        // скрипт ПО ПУТИ и по ходу проигрывания выгружает сам ассет своим resource-provider'ом — сериализованная
        // ссылка на тот же ассет после этого становится Unity fake-null и в пресете, и в кэше базы.
        [SerializeField, ResourcePopup(ScriptsConfiguration.DefaultPathPrefix)]
        // Имя метода строкой, не nameof: FindScript только в редакторе
        [Sirenix.OdinInspector.InlineButton("FindScript", "Find", ShowIf = "@!string.IsNullOrEmpty(scriptPath)")]
        private string scriptPath;

        /// <summary>Путь проигрываемого сценария в реестре Naninovel; не задан — пусто. Нужен снаружи (валидатор связей, привязка к квесту по логике).</summary>
        public string ScriptPath => scriptPath;

        private IChoiceHandlerManager _choiceManager;

        private bool _playing;

        private IChoiceHandlerManager ChoiceManager =>
            _choiceManager ??= Engine.GetServiceOrErr<IChoiceHandlerManager>();

        public override async Cysharp.Threading.Tasks.UniTask<bool> Run(CancellationToken token)
        {
            while (NaniWrapper.NaniIsPlaying())
                await Cysharp.Threading.Tasks.UniTask.Yield();
            if (token.IsCancellationRequested)
                return true;
            NaniWrapper.ResetNani();

            if (string.IsNullOrEmpty(scriptPath))
            {
                // В спин-луп не уходим.
                Debug.LogError($"{nameof(RunNaniScript)}: путь скрипта не задан.");
                return true;
            }

            if (token.IsCancellationRequested)
                return true;

            // Через шлюз NaniWrapper, а не напрямую LoadAndPlay: между Load и Play есть асинхронное окно,
            // в котором плеер ещё не Playing. Параллельный запуск (другой квест, катсцена галереи) успевал
            // войти в него и своим UnloadAll() освободить уже подготовленный ассет — отсюда падение
            // «Failed to get '<path>' resource of type 'Naninovel.Script': not loaded» на Play.
            await NaniWrapper.PlayScript(scriptPath, token: token);
            return true;
        }

#if UNITY_EDITOR
        // Кнопка «Find» у поля: выделить ассет сценария в окне Project
        private void FindScript() => NaniScriptPathCheck.Find(scriptPath);

        protected override string GetEditorLabel() =>
            $"Run NaniScript {(string.IsNullOrEmpty(scriptPath) ? "[NOT SET]" : scriptPath)}";

        /// <summary>
        /// Самопроверка для Data Tests (через владельца — <c>QuestPreset</c>): сценарий не назначен, путь в пустоту.
        /// </summary>
        public IReadOnlyList<SelfCheckIssue> SelfCheck()
        {
            var issues = new List<SelfCheckIssue>();
            if (string.IsNullOrEmpty(scriptPath))
                issues.Add(new SelfCheckIssue(nameof(scriptPath), SelfCheckIssueKind.Error,
                    "Сценарий не назначен: логика ничего не запустит (в игре — ошибка в консоль)."));
            else
                NaniScriptPathCheck.AddIfMissing(issues, nameof(scriptPath), scriptPath);
            return issues;
        }
#endif
    }
}
