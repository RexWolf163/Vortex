using System;
using System.Linq;
using System.Threading;
using Naninovel;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.Core.Extensions.LogicExtensions;
using Vortex.NaniExtensions.Core;
using Vortex.Sdk.Quests.QuestsLogics;
#if UNITY_EDITOR
using System.Collections.Generic;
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

        private bool _isRun;

        private IChoiceHandlerManager _choiceManager;

        private IChoiceHandlerManager ChoiceManager =>
            _choiceManager ??= Engine.GetServiceOrErr<IChoiceHandlerManager>();

        public override async Cysharp.Threading.Tasks.UniTask<bool> Run(CancellationToken token)
        {
            var player = NaniWrapper.ScriptPlayer;
            if (string.IsNullOrEmpty(scriptPath) && player.PlayedScript != null)
                return true;

            NaniWrapper.OnNaniStop += OnStopped;
            _isRun = NaniWrapper.NaniIsPlaying();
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
                NaniWrapper.OnNaniStop -= OnStopped;
            }

            return true;
        }

        private void OnStopped() => _isRun = NaniWrapper.NaniIsPlaying();

#if UNITY_EDITOR
        // Кнопка «Find» у поля: выделить ассет сценария в окне Project
        private void FindScript() => NaniScriptPathCheck.Find(scriptPath);

        protected override string GetEditorLabel() =>
            $"Wait Stopping NaniScript {(string.IsNullOrEmpty(scriptPath) ? "[NOT SET]" : scriptPath)}";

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
