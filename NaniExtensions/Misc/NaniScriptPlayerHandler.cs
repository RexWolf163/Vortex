using Cysharp.Threading.Tasks;
using Naninovel;
using Sirenix.OdinInspector;
using UnityEngine;
using Vortex.NaniExtensions.Core;

namespace Vortex.NaniExtensions.Misc
{
    /// <summary>
    /// Управление плеером сценариев Naninovel (<see cref="IScriptPlayer"/>) через <see cref="NaniWrapper"/>:
    /// запуск заданного сценария, останов, возобновление, режимы промотки, авточтения и ожидания ввода.
    ///
    /// Публичные методы рассчитаны на вызов из UI и состояний <c>UIStateSwitcher</c> (<c>EventFire</c>); в Play Mode
    /// те же методы доступны кнопками инспектора.
    ///
    /// Запуск идёт только через шлюз <see cref="NaniWrapper.PlayScript"/>, не <c>LoadAndPlay</c> напрямую.
    /// До готовности движка Naninovel вызовы не исполняются — ошибка в лог
    /// </summary>
    public class NaniScriptPlayerHandler : MonoBehaviour
    {
        // Путь реестра Naninovel, а не ссылка на ассет Script: ассет выгружается Naninovel'ом по ходу проигрывания,
        // и сериализованная ссылка на него становится Unity fake-null (см. RunNaniScript)
        [SerializeField, ResourcePopup(ScriptsConfiguration.DefaultPathPrefix)]
        [Tooltip("Сценарий, который запускает Play.")]
        private string scriptPath;

        /// <summary>
        /// Запустить заданный сценарий с начала. Идущий сценарий сменяется заданным
        /// </summary>
        [Button, EnableIf("@UnityEngine.Application.isPlaying"), HorizontalGroup("Playback")]
        public void Play()
        {
            if (!IsReady(nameof(Play)))
                return;

            if (string.IsNullOrEmpty(scriptPath))
            {
                Debug.LogError($"[{nameof(NaniScriptPlayerHandler)}] Play: путь сценария не задан.", this);
                return;
            }

            NaniWrapper.PlayScript(scriptPath).Forget();
        }

        /// <summary>
        /// Остановить сценарий полностью (<c>ScriptPlayer.ResetService</c>): прервать проигрывание, отменить
        /// выполняемые команды, сбросить ожидание ввода, авточтение, промотку и текущий сценарий.
        ///
        /// Голый <c>ScriptPlayer.Stop()</c> не годится: остановка на реплике оставляет ожидание ввода, и следующий
        /// запущенный сценарий стоит до клика игрока на первой команде — плеер выглядит занятым, запуски ждут.
        /// Видимый выбор и принтеры сброс не скрывает. Возобновить сценарий после этого нельзя
        /// </summary>
        [Button, EnableIf("@UnityEngine.Application.isPlaying"), HorizontalGroup("Playback")]
        public void Stop()
        {
            if (IsReady(nameof(Stop)))
                NaniWrapper.ScriptPlayer.ResetService();
        }

        /// <summary>
        /// Возобновить остановленный самим сценарием (<c>@stop</c>) проигрывание с текущей команды. После
        /// <see cref="Stop"/> возобновлять нечего — сценарий сброшен
        /// </summary>
        [Button, EnableIf("@UnityEngine.Application.isPlaying"), HorizontalGroup("Playback")]
        public void Resume()
        {
            if (!IsReady(nameof(Resume)))
                return;

            if (NaniWrapper.ScriptPlayer.PlayedScript == null)
            {
                Debug.LogError($"[{nameof(NaniScriptPlayerHandler)}] Resume: нет сценария для возобновления.", this);
                return;
            }

            NaniWrapper.ScriptPlayer.Resume();
        }

        /// <summary>
        /// Включить или выключить режим промотки
        /// </summary>
        [Button, EnableIf("@UnityEngine.Application.isPlaying")]
        public void SetSkip(bool enabled)
        {
            if (IsReady(nameof(SetSkip)))
                NaniWrapper.ScriptPlayer.SetSkipEnabled(enabled);
        }

        /// <summary>
        /// Включить или выключить режим авточтения
        /// </summary>
        [Button, EnableIf("@UnityEngine.Application.isPlaying")]
        public void SetAutoPlay(bool enabled)
        {
            if (IsReady(nameof(SetAutoPlay)))
                NaniWrapper.ScriptPlayer.SetAutoPlayEnabled(enabled);
        }

        /// <summary>
        /// Включить или выключить ожидание ввода игрока перед следующей командой
        /// </summary>
        [Button, EnableIf("@UnityEngine.Application.isPlaying")]
        public void SetWaitingForInput(bool enabled)
        {
            if (IsReady(nameof(SetWaitingForInput)))
                NaniWrapper.ScriptPlayer.SetWaitingForInputEnabled(enabled);
        }

        /// <summary>
        /// Движок Naninovel готов: до этого сервисы недоступны
        /// </summary>
        private bool IsReady(string method)
        {
            if (Engine.Initialized)
                return true;

            Debug.LogError($"[{nameof(NaniScriptPlayerHandler)}] {method}: Naninovel не инициализирован.", this);
            return false;
        }
    }
}
