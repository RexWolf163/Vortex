using System;

namespace Vortex.Sdk.SaveNameGeneratorSystem.Logics
{
    /// <summary>
    /// Правило формирования имени сейва: отвечает строкой или отказом. Правила перечислены в
    /// <c>SaveNameGeneratorSettings</c> по убыванию приоритета — имя даёт первое, ответившее непустой строкой.
    /// </summary>
    [Serializable]
    public abstract class SaveNameLogic
    {
        /// <summary>
        /// Имя сейва на момент запроса сохранения; null или пустая строка — правило не применимо, очередь
        /// переходит к следующему.
        /// </summary>
        public abstract string GetName();
    }
}
