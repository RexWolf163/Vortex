using UnityEngine;
using Vortex.Sdk.Core.GameCore;

namespace Vortex.Sdk.SaveNameGeneratorSystem.Buffer
{
    /// <summary>
    /// Буфер имени сейва: строка, которую задаёт вёрстка (<c>SaveNameBufferHandler</c>) или код. В имя сейва она
    /// попадает через логику <c>BufferSaveNameLogic</c> в списке настроек.
    ///
    /// Значение держится до следующей записи. Сбрасывается на границе сессии — при переходе игры в
    /// <see cref="GameStates.Loading"/> (новая игра и загрузка сейва проходят через него до включения содержимого
    /// сессии), чтобы имя прошлой сессии не попало в сейв новой.
    ///
    /// Ответственность: буфер — одна строка, «последняя запись побеждает». Владельца, приоритета и стека у него нет:
    /// какое имя действует в данный момент, определяет вёрстка — порядком включения хэндлеров.
    ///
    /// Граничные случаи (by design, решаются вёрсткой):
    /// <list type="bullet">
    /// <item>несколько хэндлеров включились в одном кадре — действует включившийся последним; порядок
    /// <c>OnEnable</c> между ними Unity не гарантирует;</item>
    /// <item>выключение хэндлера буфер не трогает — его имя держится до включения следующего хэндлера или
    /// сброса, к имени внешнего контекста буфер не возвращается;</item>
    /// <item>хэндлер, оставшийся включённым через загрузку сейва, после сброса имя заново не выставляет — до его
    /// повторного включения сейв получит имя от следующих логик или по умолчанию.</item>
    /// </list>
    /// </summary>
    public static class SaveNameBuffer
    {
        /// <summary>
        /// Текущее имя; null или пустая строка — имя не задано
        /// </summary>
        public static string Value { get; private set; }

        /// <summary>
        /// Перезаписать имя; null или пустая строка — снять
        /// </summary>
        public static void Set(string value) => Value = value;

        // До загрузки первой сцены: при выключенной перезагрузке домена значение прошлого запуска не переживает
        // старт, а запись хэндлеров первой сцены (их OnEnable идёт позже) не стирается
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnStart() => Value = null;

        [RuntimeInitializeOnLoadMethod]
        private static void Init()
        {
            GameController.OnGameStateChanged -= OnGameStateChanged;
            GameController.OnGameStateChanged += OnGameStateChanged;
        }

        private static void OnGameStateChanged()
        {
            if (GameController.GetState() == GameStates.Loading)
                Value = null;
        }
    }
}
