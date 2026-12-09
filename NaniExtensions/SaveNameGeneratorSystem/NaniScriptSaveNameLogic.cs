using System;
using Naninovel;
using UnityEngine;
using Vortex.NaniExtensions.Core;
using Vortex.Sdk.SaveNameGeneratorSystem.Logics;

namespace Vortex.NaniExtensions.SaveNameGeneratorSystem
{
    /// <summary>
    /// Имя по играющему сценарию Naninovel: шаблон с путём текущего скрипта. Naninovel не играет
    /// (<see cref="NaniWrapper.NaniIsPlaying"/>) или текущего скрипта нет — правило не применимо.
    ///
    /// Граничный случай (by design): пока новый скрипт грузится через шлюз запуска, Naninovel считается играющим, а
    /// текущим скриптом ещё числится прошлый — сейв на этом стыке получит имя прошлого сценария.
    /// </summary>
    [Serializable]
    public sealed class NaniScriptSaveNameLogic : SaveNameLogic
    {
        [SerializeField, Tooltip("Шаблон имени: {0} — ресурсный путь играющего скрипта.")]
        private string pattern = "Nani_{0}";

        public override string GetName()
        {
            // Движок не поднят (меню до первой игры) — сервисов нет, спрашивать плеер нельзя
            if (!Engine.Initialized || !NaniWrapper.NaniIsPlaying())
                return null;

            var script = NaniWrapper.ScriptPlayer.PlayedScript;
            return script == null ? null : string.Format(pattern, script.Path);
        }
    }
}
