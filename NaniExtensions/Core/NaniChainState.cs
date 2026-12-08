using System.Collections.Generic;
using Naninovel;

namespace Vortex.NaniExtensions.Core
{
    /// <summary>
    /// Состояние идущей цепочки сценариев — только в памяти, в сейв не пишется. Снимается целиком заменой экземпляра,
    /// поэтому поля не живут дольше своей цепочки.
    /// </summary>
    public sealed class NaniChainState
    {
        /// <summary>
        /// Путь, которым запущена цепочка. <c>null</c> — цепочки нет (контракт <c>NaniWrapper.ChainRootScript</c>:
        /// именно <c>null</c>, а не пустая строка, как у остальных строк этого типа)
        /// </summary>
        public string RootScript { get; internal set; }

        /// <summary>Запуск цепочки настроен на сохранение позиции</summary>
        public bool IsResumable { get; internal set; }

        /// <summary>
        /// GUID квеста, запустившего цепочку. Пусто — источника-квеста нет (цепочка своего механизма разработчика)
        /// </summary>
        public string SourceQuestGuid { get; internal set; } = string.Empty;

        /// <summary>
        /// Порядковый номер (0-based) <c>WaitStopNaniScript</c>, ловящей корень, среди <c>WaitStop</c> квеста-источника;
        /// −1 — нет. При непустом <see cref="SourceQuestGuid"/> значение −1 означает квестовую цепочку без ловящей
        /// <c>WaitStop</c>
        /// </summary>
        public int SourceWaitStopOrdinal { get; internal set; } = -1;

        /// <summary>
        /// Копия переменных Naninovel в момент запуска цепочки. Пусто — цепочка запущена без сохранения позиции
        /// </summary>
        public IReadOnlyList<CustomVariable> StartVariables { get; internal set; } = new CustomVariable[0];
    }
}
