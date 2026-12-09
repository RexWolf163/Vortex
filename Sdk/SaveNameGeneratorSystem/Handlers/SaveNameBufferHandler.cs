using UnityEngine;
using Vortex.Sdk.SaveNameGeneratorSystem.Buffer;

namespace Vortex.Sdk.SaveNameGeneratorSystem.Handlers
{
    /// <summary>
    /// Задаёт имя сейва из вёрстки: на включении перезаписывает буфер (<see cref="SaveNameBuffer"/>) своей строкой.
    /// На выключении буфер не трогает — имя держится до включения следующего хэндлера или границы сессии.
    /// Действует включившийся последним; сброс на границе сессии включённый хэндлер не перебивает. Расстановка
    /// хэндлеров и порядок их включения — ответственность вёрстки (граничные случаи — <see cref="SaveNameBuffer"/>).
    ///
    /// Наследник меняет источник строки через <see cref="GetName"/>.
    /// </summary>
    public class SaveNameBufferHandler : MonoBehaviour
    {
        [SerializeField, Tooltip("Имя сейва, пока не включится другой хэндлер. Пусто — снять имя.")]
        private string saveName;

        protected virtual void OnEnable() => SaveNameBuffer.Set(GetName());

        /// <summary>
        /// Строка для буфера; null или пустая — снять имя
        /// </summary>
        protected virtual string GetName() => saveName;
    }
}
